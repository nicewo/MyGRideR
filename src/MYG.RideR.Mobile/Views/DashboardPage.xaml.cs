using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Mobile.Interfaces;
using MYG.RideR.Mobile.Services;
using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class DashboardPage : ContentPage
{
    private readonly DashboardViewModel _viewModel;
    private readonly IErrorReporter _errorReporter;
    private static bool _reportPrompted;
    private IDispatcherTimer? _routeTimer;
    private readonly SafeAreaEdges _portraitSafeArea;
    private bool _isLandscape;
    private Window? _window;
    private bool _appeared;
    private bool _windowStopped;

    public DashboardPage(DashboardViewModel viewModel, IErrorReporter errorReporter)
    {
        InitializeComponent();
        _viewModel = viewModel;
        _errorReporter = errorReporter;
        BindingContext = _viewModel;
        _portraitSafeArea = SafeAreaEdges;
        Body.SizeChanged += (_, _) => Dispatcher.Dispatch(UpdateLandscapeSizes);
    }

    protected override void OnSizeAllocated(double width, double height)
    {
        base.OnSizeAllocated(width, height);

        var landscape = DashboardLayout.IsLandscape(width, height);
        if (width <= 0 || height <= 0 || landscape == _isLandscape)
            return;

        _isLandscape = landscape;
        // Görsel ağaç yerleşim turu bittikten sonra değiştirilir.
        Dispatcher.Dispatch(ApplyLayout);
    }

    // Yalnızca kadran taşınır; harita denetimi yerinden oynatılmadığı için yeniden oluşturulmaz.
    private void ApplyLayout()
    {
        var landscape = _isLandscape;

        SafeAreaEdges = landscape ? new SafeAreaEdges(SafeAreaRegions.Container) : _portraitSafeArea;
        RootGrid.RowDefinitions[0].Height = landscape ? 44 : 56;
        Toolbar.SetCompact(landscape);

        ClockCard.Padding = CompassCard.Padding = landscape ? new Thickness(10, 2) : new Thickness(14, 10);
        ClockLabel.FontSize = landscape ? 22 : 40;
        DateLabel.IsVisible = CompassIcon.IsVisible = SatelliteCaption.IsVisible = !landscape;

        if (landscape && Gauge.Parent == ContentStack)
        {
            ContentStack.Remove(Gauge);
            Gauge.Margin = new Thickness(12, 0, 0, 0);
            Gauge.VerticalOptions = LayoutOptions.Center;
            Body.Add(Gauge, 0);
        }
        else if (!landscape && Gauge.Parent == Body)
        {
            Body.Remove(Gauge);
            Gauge.Margin = new Thickness(0, 8, 0, 0);
            Gauge.VerticalOptions = LayoutOptions.Fill;
            ContentStack.Insert(1, Gauge);
        }

        if (landscape)
        {
            UpdateLandscapeSizes();
        }
        else
        {
            Gauge.SetDiameter(DashboardLayout.PortraitGaugeDiameter);
            MapView.HeightRequest = DashboardLayout.PortraitMapHeight;
        }
    }

    private void UpdateLandscapeSizes()
    {
        if (!_isLandscape || Body.Width <= 0 || Body.Height <= 0)
            return;

        Gauge.SetDiameter(DashboardLayout.LandscapeGaugeDiameter(Body.Width, Body.Height));
        MapView.HeightRequest = DashboardLayout.LandscapeMapHeight(Body.Height);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        _viewModel.StartClock();
        _viewModel.PositionChanged -= ViewModel_PositionChanged;
        _viewModel.PositionChanged += ViewModel_PositionChanged;
        _viewModel.ApproximateChanged -= ViewModel_ApproximateChanged;
        _viewModel.ApproximateChanged += ViewModel_ApproximateChanged;
        // OnDisappearing does not run when the app goes to the background.
        WatchWindow(Window);
        _viewModel.SetForeground(true);
        StartRouteTimer();
        _appeared = true;
        _windowStopped = false;
        _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        _viewModel.PropertyChanged += ViewModel_PropertyChanged;
        ApplyKeepScreenOn();

        try
        {
            await _viewModel.InitializeAsync();
            await _viewModel.StartLiveAsync();
            await OfferErrorReportAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dashboard initialization failed: {ex}");
        }
    }

    private void ViewModel_PositionChanged(double lat, double lon, double? course) =>
        MapView.UpdatePosition(lat, lon, course);

    private void ViewModel_ApproximateChanged(ApproximateLocation? location)
    {
        if (location is null)
            MapView.ClearApproximate();
        else
            MapView.ShowApproximate(location.Latitude, location.Longitude, location.AccuracyMeters);
    }

    private void WatchWindow(Window? window)
    {
        if (_window is not null)
        {
            _window.Stopped -= Window_Stopped;
            _window.Resumed -= Window_Resumed;
        }

        _window = window;
        if (_window is not null)
        {
            _window.Stopped += Window_Stopped;
            _window.Resumed += Window_Resumed;
        }
    }

    private void Window_Stopped(object? sender, EventArgs e)
    {
        _windowStopped = true;
        ApplyKeepScreenOn();
        _viewModel.SetForeground(false);
    }

    private void Window_Resumed(object? sender, EventArgs e)
    {
        _windowStopped = false;
        ApplyKeepScreenOn();
        _viewModel.SetForeground(true);
    }

    private void ViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(DashboardViewModel.IsRideInProgress))
            ApplyKeepScreenOn();
    }

    // Yalnızca ekranın kendiliğinden kararmasını engeller; güç tuşu yine çalışır.
    private void ApplyKeepScreenOn()
    {
        var keepOn = KeepScreenOnPolicy.ShouldKeepOn(
            KeepScreenOnSettings.Mode, _viewModel.IsRideInProgress, _appeared && !_windowStopped);

        MainThread.BeginInvokeOnMainThread(() =>
        {
            try
            {
                DeviceDisplay.Current.KeepScreenOn = keepOn;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"KeepScreenOn failed: {ex}");
            }
        });
    }

    private void StartRouteTimer()
    {
        if (_routeTimer is null)
        {
            _routeTimer = Dispatcher.CreateTimer();
            _routeTimer.Interval = TimeSpan.FromSeconds(5);
            _routeTimer.Tick += (_, _) =>
                MapView.SetRoute(_viewModel.IsRecording ? _viewModel.GetCurrentRoutePoints() : []);
        }

        _routeTimer.Start();
    }

    private async Task OfferErrorReportAsync()
    {
        if (_reportPrompted || !await _errorReporter.HasUnreportedAsync())
            return;

        _reportPrompted = true;
        if (await DisplayAlertAsync("Hata kaydı", "Uygulamada hata kaydedildi. Rapor e-postayla gönderilsin mi?", "Gönder", "Sonra"))
            await _errorReporter.SendAsync();
    }

    protected override async void OnDisappearing()
    {
        _appeared = false;
        _viewModel.PropertyChanged -= ViewModel_PropertyChanged;
        ApplyKeepScreenOn();
        _viewModel.StopClock();
        _viewModel.PositionChanged -= ViewModel_PositionChanged;
        _viewModel.ApproximateChanged -= ViewModel_ApproximateChanged;
        WatchWindow(null);
        MapView.ClearApproximate();
        _routeTimer?.Stop();
        base.OnDisappearing();

        try
        {
            await _viewModel.StopLiveAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Dashboard live feed release failed: {ex}");
        }
    }
}
