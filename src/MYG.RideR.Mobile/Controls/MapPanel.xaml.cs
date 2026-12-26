using Mapsui;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Nts;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using MYG.RideR.Application.Navigation;
using NetTopologySuite.Geometries;
using Brush = Mapsui.Styles.Brush;
using Color = Mapsui.Styles.Color;
using Pen = Mapsui.Styles.Pen;

namespace MYG.RideR.Mobile.Controls;

public partial class MapPanel : ContentView
{
    private const double InitialResolution = 4;

    private readonly MemoryLayer _navigationLayer;
    private ActiveRoute? _navigation;
    private readonly MemoryLayer _routeLayer;
    private readonly MemoryLayer _positionLayer;
    private bool _follow = true;
    private bool _programmatic;
    private bool _hasFix;
    private (double Lat, double Lon)? _approximate;
    private bool _zoomedToApproximate;
    private double _lastLat;
    private double _lastLon;

    public MapPanel()
    {
        InitializeComponent();

        Map.Map.BackColor = MapStyles.Background; // MapBackground; shows through the dimmed tiles
        Map.Map.Layers.Add(MapStyles.CreateBaseLayer());

        // Added first so the recorded line is drawn over the planned one.
        _navigationLayer = new MemoryLayer { Name = "Navigation", Style = null };
        Map.Map.Layers.Add(_navigationLayer);
        _routeLayer = new MemoryLayer { Name = "Route", Style = null };
        _positionLayer = new MemoryLayer { Name = "Position", Style = null };
        Map.Map.Layers.Add(_routeLayer);
        Map.Map.Layers.Add(_positionLayer);

        // North-up map: two-finger rotation turned labels upside down on the dashboard.
        Map.Map.Navigator.RotationLock = true;
        Map.Map.Navigator.ViewportChanged += (_, _) =>
        {
            if (!_programmatic && (_hasFix || _approximate is not null))
            {
                _follow = false;
            }
        };
    }

    public void UpdatePosition(double lat, double lon, double? courseDeg)
    {
        CoordinateLabel.Text = MYG.RideR.Application.Dashboard.LiveReadout.CoordinateText(lat, lon);
        _lastLat = lat;
        _lastLon = lon;
        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        var point = new MPoint(x, y);

        var feature = MapStyles.CreateDot(lat, lon, MapStyles.NeonBlue);
        _positionLayer.Features = [feature];
        _positionLayer.DataHasChanged();

        var restoreZoom = _zoomedToApproximate;
        _zoomedToApproximate = false;
        _approximate = null;

        if (!_hasFix)
        {
            _hasFix = true;
            _follow = true;
            Center(point, InitialResolution, zoom: true);
        }
        else if (_follow)
        {
            // Coming back from the approximate view also restores the riding zoom.
            Center(point, InitialResolution, zoom: restoreZoom);
        }
    }

    /// <summary>Faded marker and accuracy circle, shown while there is no GPS fix.</summary>
    public void ShowApproximate(double lat, double lon, double accuracyMeters)
    {
        // While a planned route is shown the view is not pulled away from it.
        if (_approximate is null && _navigation is null)
            _follow = true;
        _approximate = (lat, lon);

        _positionLayer.Features =
        [
            MapStyles.CreateAccuracyCircle(lat, lon, accuracyMeters),
            MapStyles.CreateFadedDot(lat, lon)
        ];
        _positionLayer.DataHasChanged();

        if (_follow)
        {
            var viewSize = Math.Min(Map.Width, Map.Height);
            var resolution = MapStyles.ResolutionToFit(lat, accuracyMeters, viewSize, InitialResolution);
            Center(MapStyles.ToMercator(lat, lon), resolution, zoom: true);
            _zoomedToApproximate = true;
        }
    }

    /// <summary>Removes the approximate marker and puts the last GPS marker back, if there was one.</summary>
    public void ClearApproximate()
    {
        if (_approximate is null)
            return;

        _approximate = null;
        _positionLayer.Features = _hasFix ? [MapStyles.CreateDot(_lastLat, _lastLon, MapStyles.NeonBlue)] : [];
        _positionLayer.DataHasChanged();
    }

    public void SetRoute(IReadOnlyList<(double Lat, double Lon)> points)
    {
        var route = MapStyles.CreateRoute(points);
        _routeLayer.Features = route is null ? [] : [route];
        _routeLayer.DataHasChanged();
    }

    public event EventHandler? SearchRequested;

    public event EventHandler? RouteCloseRequested;

    public event EventHandler? GroupRequested;

    /// <summary>The group button exists only while a relay address is set.</summary>
    public void SetGroupAvailable(bool available) => GroupButton.IsVisible = available;

    /// <summary>Shows or removes the planned route; a new route is zoomed to as a whole.</summary>
    public void SetNavigation(ActiveRoute? route)
    {
        SearchButton.IsVisible = route is null;
        RouteCard.IsVisible = route is not null;
        if (ReferenceEquals(route, _navigation))
            return;

        _navigation = route;
        var feature = route is null
            ? null
            : MapStyles.CreateRoute(
                route.Route.Points.Select(p => (p.Latitude, p.Longitude)).ToList(),
                MapStyles.NavigationColor,
                6);
        _navigationLayer.Features = feature is null ? [] : [feature];
        _navigationLayer.DataHasChanged();

        if (route is null)
            return;

        RouteSummaryLabel.Text = RouteText.Summary(route);
        RouteDestinationLabel.Text = route.Destination;

        if (!route.IsReroute && feature?.Extent is { } extent)
        {
            _follow = false;
            _programmatic = true;
            try
            {
                var margin = Math.Max(100, Math.Max(extent.Width, extent.Height) * 0.2);
                Map.Map.Navigator.ZoomToBox(extent.Grow(margin));
            }
            finally
            {
                _programmatic = false;
            }
        }
    }

    private void SearchClicked(object? sender, EventArgs e) => SearchRequested?.Invoke(this, EventArgs.Empty);

    private void GroupClicked(object? sender, EventArgs e) => GroupRequested?.Invoke(this, EventArgs.Empty);

    private void CloseRouteClicked(object? sender, EventArgs e) => RouteCloseRequested?.Invoke(this, EventArgs.Empty);

    private void Center(MPoint point, double? resolution, bool zoom)
    {
        _programmatic = true;
        try
        {
            if (zoom && resolution is { } r)
                Map.Map.Navigator.CenterOnAndZoomTo(point, r);
            else
                Map.Map.Navigator.CenterOn(point);
        }
        finally
        {
            _programmatic = false;
        }
    }

    private void LocateClicked(object? sender, EventArgs e)
    {
        // Uses the last live sample pushed by the dashboard; no separate Geolocation request.
        if (!_hasFix && _approximate is null)
        {
            return;
        }

        _follow = true;
        var (lat, lon) = _approximate ?? (_lastLat, _lastLon);
        Center(MapStyles.ToMercator(lat, lon), null, zoom: false);
    }

    private async void LayersClicked(object? sender, EventArgs e) =>
        await Shell.Current.CurrentPage.DisplayAlertAsync("Katmanlar", "Harita: OpenStreetMap (© OpenStreetMap contributors).", "Tamam");
}
