using MYG.RideR.Application.Dashboard;
using MYG.RideR.Mobile.Interfaces;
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
        StartRouteTimer();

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
        _viewModel.StopClock();
        _viewModel.PositionChanged -= ViewModel_PositionChanged;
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
