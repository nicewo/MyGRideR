using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Application.Groups;
using MYG.RideR.Application.Navigation;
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
    private IReadOnlyList<DashboardCard> _cards = DashboardCardSettings.Load();

    private readonly NavigationSession _navigation;
    private readonly RouteGuide _guide;
    private bool _openingSearch;
    private bool _openingGroup;
    private readonly IGroupRideService _groups;
    private readonly ILiveLocationFeed _feed;
    private readonly TimeProvider _time;
    private IDispatcherTimer? _groupTimer;

    public DashboardPage(
        DashboardViewModel viewModel, IErrorReporter errorReporter, NavigationSession navigation, RouteGuide guide,
        IGroupRideService groups, ILiveLocationFeed feed, TimeProvider time)
    {
        InitializeComponent();
        _navigation = navigation;
        _guide = guide;
        _groups = groups;
        _feed = feed;
        _time = time;
        MapView.GroupRequested += MapView_GroupRequested;
        MapView.SearchRequested += MapView_SearchRequested;
        MapView.RouteCloseRequested += MapView_RouteCloseRequested;
        _viewModel = viewModel;
        _errorReporter = errorReporter;
        BindingContext = _viewModel;
        _portraitSafeArea = SafeAreaEdges;
        Body.SizeChanged += (_, _) => Dispatcher.Dispatch(UpdateLandscapeSizes);
        TurnCard.SizeChanged += (_, _) => Dispatcher.Dispatch(UpdateLandscapeSizes);
        GroupBadge.SizeChanged += (_, _) => Dispatcher.Dispatch(UpdateLandscapeSizes);
        ApplyCards();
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
        DateLabel.IsVisible = CompassIcon.IsVisible = SatelliteCaption.IsVisible = !landscape;

        if (landscape && Gauge.Parent == CardsGrid)
        {
            CardsGrid.Remove(Gauge);
            Grid.SetRow((BindableObject)Gauge, 0);
            Grid.SetColumnSpan((BindableObject)Gauge, 1);
            Gauge.Margin = new Thickness(12, 0, 0, 0);
            Gauge.VerticalOptions = LayoutOptions.Center;
            Body.Add(Gauge, 0);
        }
        else if (!landscape && Gauge.Parent == Body)
        {
            Body.Remove(Gauge);
            // Grid.Column sol sütun için 0'a ayarlanmıştı; ızgarada iki sütunu da kaplar.
            Grid.SetColumnSpan((BindableObject)Gauge, 2);
            Gauge.Margin = new Thickness(0, 8, 0, 0);
            Gauge.VerticalOptions = LayoutOptions.Fill;
            CardsGrid.Add(Gauge);
        }

        ApplyCards();

        if (landscape)
            UpdateLandscapeSizes();
        else
            Gauge.SetDiameter(DashboardLayout.PortraitGaugeDiameter);
    }

    // Kartlar ızgarada yalnızca yer ve görünürlük değiştirir.
    private void ApplyCards()
    {
        var arrangement = DashboardCards.Arrange(_cards, gaugeInline: !_isLandscape);

        var rows = new RowDefinitionCollection();
        for (var i = 0; i < arrangement.RowCount; i++)
            rows.Add(new RowDefinition(GridLength.Auto));
        CardsGrid.RowDefinitions = rows;

        if (!_isLandscape)
            Grid.SetRow((BindableObject)Gauge, arrangement.GaugeRow);

        foreach (var card in _cards)
        {
            var view = CardView(card.Id);
            var placement = arrangement.Cards.FirstOrDefault(p => p.Card.Id == card.Id);
            Grid.SetRow((BindableObject)view, placement?.Row ?? 0);
            Grid.SetColumn((BindableObject)view, placement?.Column ?? 0);
            Grid.SetColumnSpan((BindableObject)view, placement?.ColumnSpan ?? 1);
            view.IsVisible = card.Visible;
        }

        AltitudeHeadingLabel.IsVisible = _cards.Any(c => c.Id == DashboardCards.Heading && c.Visible);
        ApplyCardSizes();
    }

    private void ApplyCardSizes()
    {
        ClockLabel.FontSize = (_isLandscape ? 22 : 40) * CardScale(DashboardCards.Clock);

        var heading = CardScale(DashboardCards.Heading);
        CompassIcon.FontSize = SatelliteLabel.FontSize = 20 * heading;
        CompassHeadingLabel.FontSize = 14 * heading;

        DurationValue.FontSize = 28 * CardScale(DashboardCards.Duration);
        DistanceValue.FontSize = 28 * CardScale(DashboardCards.Distance);
        AverageSpeedValue.FontSize = 28 * CardScale(DashboardCards.AverageSpeed);
        MaximumSpeedValue.FontSize = 28 * CardScale(DashboardCards.MaximumSpeed);
        GpsAccuracyValue.FontSize = 28 * CardScale(DashboardCards.GpsAccuracy);

        var odometer = CardScale(DashboardCards.Odometer);
        OdometerCaption.FontSize = 12 * odometer;
        OdometerValue.FontSize = 14 * odometer;

        AltitudeValue.FontSize = AltitudeHeadingLabel.FontSize = 14 * CardScale(DashboardCards.Altitude);

        if (!_isLandscape)
            MapView.HeightRequest = PortraitMapHeight();
    }

    private double CardScale(string id) => DashboardCards.FontScale(_cards.First(c => c.Id == id).Size);

    private double PortraitMapHeight() =>
        DashboardCards.MapHeight(_cards.First(c => c.Id == DashboardCards.Map).Size);

    private View CardView(string id) => id switch
    {
        DashboardCards.Clock => ClockCard,
        DashboardCards.Heading => CompassCard,
        DashboardCards.Duration => DurationCard,
        DashboardCards.Distance => DistanceCard,
        DashboardCards.AverageSpeed => AverageSpeedCard,
        DashboardCards.MaximumSpeed => MaximumSpeedCard,
        DashboardCards.Odometer => OdometerCard,
        DashboardCards.Map => MapView,
        DashboardCards.Altitude => AltitudeCard,
        DashboardCards.GpsAccuracy => GpsAccuracyCard,
        _ => throw new ArgumentOutOfRangeException(nameof(id), id, null)
    };

    // Düzenleme sayfasından dönüşte yeni düzen uygulanır.
    private void ReloadCards()
    {
        var cards = DashboardCardSettings.Load();
        if (cards.SequenceEqual(_cards))
            return;

        _cards = cards;
        ApplyCards();
        UpdateLandscapeSizes();
    }

    private void UpdateLandscapeSizes()
    {
        if (!_isLandscape || Body.Width <= 0 || Body.Height <= 0)
            return;

        Gauge.SetDiameter(DashboardLayout.LandscapeGaugeDiameter(Body.Width, Body.Height));
        // Dönüş kartı ve grup rozeti görünürken harita kalan yüksekliğe sığar.
        var scrollHeight = Body.Height - OccupiedHeight(TurnCard) - OccupiedHeight(GroupBadge);
        MapView.HeightRequest = DashboardLayout.LandscapeMapHeight(scrollHeight, PortraitMapHeight());
    }

    private static double OccupiedHeight(View view) =>
        view.IsVisible && view.Height > 0 ? view.Height + view.Margin.VerticalThickness : 0;

    private void Groups_Changed() => MainThread.BeginInvokeOnMainThread(ApplyGroup);

    // Haritadaki üyeler ve durum rozeti. Zamanlayıcı, mesaj gelmese de tazeliği ilerletir.
    private void ApplyGroup()
    {
        // Sayfa kapandıktan sonra sırada kalan çağrı.
        if (!_appeared)
            return;

        var snapshot = _groups.Current;
        var now = _time.GetUtcNow();
        MapView.SetGroup(GroupMap.Markers(snapshot, now), GroupMap.IsInGroup(snapshot), _feed.LatestSample);

        var badge = GroupMap.BadgeText(snapshot, now);
        GroupBadgeLabel.Text = badge ?? string.Empty;
        if (GroupBadge.IsVisible == badge is not null)
            return;

        GroupBadge.IsVisible = badge is not null;
        Dispatcher.Dispatch(UpdateLandscapeSizes);
    }

    private void StartGroupTimer()
    {
        if (_groupTimer is null)
        {
            _groupTimer = Dispatcher.CreateTimer();
            _groupTimer.Interval = TimeSpan.FromSeconds(5);
            _groupTimer.Tick += (_, _) => ApplyGroup();
        }

        _groupTimer.Start();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        ReloadCards();
        MapView.SetGroupAvailable(_groups.IsAvailable);
        _guide.Changed -= Guide_Changed;
        _guide.Changed += Guide_Changed;
        ApplyGuidance();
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
        _groups.Changed -= Groups_Changed;
        _groups.Changed += Groups_Changed;
        ApplyGroup();
        StartGroupTimer();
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

    private void Guide_Changed() => MainThread.BeginInvokeOnMainThread(ApplyGuidance);

    // Haritadaki rota (yeniden hesaplama, varış) ve dönüş kartı.
    private void ApplyGuidance()
    {
        MapView.SetNavigation(_navigation.Route);

        var card = _guide.Card;
        TurnCard.IsVisible = card is not null;
        if (card is null)
            return;

        TurnArrowLabel.Text = card.Arrow;
        TurnInstructionLabel.Text = card.Instruction;
        TurnStreetLabel.Text = card.Street;
        TurnStreetLabel.IsVisible = card.Street.Length > 0;
        TurnRemainingLabel.Text = card.Remaining;
    }

    private async void MapView_SearchRequested(object? sender, EventArgs e)
    {
        if (_openingSearch)
            return;

        _openingSearch = true;
        try
        {
            // Arama sayfası açılınca canlı konum durur; başlangıç noktası burada alınır.
            _navigation.Origin = _viewModel.GetRouteOrigin();
            await Shell.Current.GoToAsync(nameof(RouteSearchPage));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Route search could not be opened: {ex}");
        }
        finally
        {
            _openingSearch = false;
        }
    }

    private async void MapView_GroupRequested(object? sender, EventArgs e)
    {
        if (_openingGroup)
            return;

        _openingGroup = true;
        try
        {
            await Shell.Current.GoToAsync(nameof(GroupRidePage));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Group page could not be opened: {ex}");
        }
        finally
        {
            _openingGroup = false;
        }
    }

    private void MapView_RouteCloseRequested(object? sender, EventArgs e)
    {
        _navigation.Route = null;
        ApplyGuidance();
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
        _groupTimer?.Stop();
        ApplyKeepScreenOn();
        _viewModel.SetForeground(false);
    }

    private void Window_Resumed(object? sender, EventArgs e)
    {
        _windowStopped = false;
        ApplyKeepScreenOn();
        _viewModel.SetForeground(true);
        ApplyGroup();
        StartGroupTimer();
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
        _guide.Changed -= Guide_Changed;
        _viewModel.StopClock();
        _viewModel.PositionChanged -= ViewModel_PositionChanged;
        _viewModel.ApproximateChanged -= ViewModel_ApproximateChanged;
        WatchWindow(null);
        MapView.ClearApproximate();
        _routeTimer?.Stop();
        _groups.Changed -= Groups_Changed;
        _groupTimer?.Stop();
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
