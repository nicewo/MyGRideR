using Mapsui;
using Mapsui.Layers;
using Mapsui.Projections;
using Mapsui.Nts;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using MYG.RideR.Application.Groups;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Core.Domain;
using NetTopologySuite.Geometries;
using Brush = Mapsui.Styles.Brush;
using Color = Mapsui.Styles.Color;
using Pen = Mapsui.Styles.Pen;

namespace MYG.RideR.Mobile.Controls;

public partial class MapPanel : ContentView
{
    private const double InitialResolution = 4;
    private const double RiderTapRadius = 28; // view units, generous for gloves

    private readonly MemoryLayer _navigationLayer;
    private ActiveRoute? _navigation;
    private readonly MemoryLayer _routeLayer;
    private readonly MemoryLayer _positionLayer;
    private bool _follow = true;
    private bool _programmatic;
    private bool _hasFix;
    private (double Lat, double Lon)? _approximate;
    private bool _zoomedToApproximate;
    private bool _zoomedToGroup;
    private readonly MemoryLayer _groupLayer;
    private IReadOnlyList<GroupMapMarker> _riders = [];
    private LocationSample? _self;
    private Guid? _selectedRider;
    private double _lastLat;
    private double _lastLon;

    public MapPanel()
    {
        InitializeComponent();

        Map.Map.BackColor = MapStyles.Background; // MapBackground; shows through the dimmed tiles
        Map.Map.Layers.Add(MapStyles.CreateBaseLayer());

        // Lowest overlay: the lines and the own position stay readable over other riders.
        _groupLayer = new MemoryLayer { Name = "Group", Style = null };
        Map.Map.Layers.Add(_groupLayer);
        Map.Map.Tapped += (_, e) => SelectRiderAt(e.WorldPosition);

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

    /// <summary>
    /// Redraws the other riders. Never moves the map. <paramref name="self"/> is only used for the distance
    /// in the info of a tapped rider.
    /// </summary>
    public void SetGroup(IReadOnlyList<GroupMapMarker> riders, bool inGroup, LocationSample? self)
    {
        ShowGroupButton.IsVisible = inGroup;
        _self = self;

        // Most refreshes outside a group have nothing to do.
        if (riders.Count == 0 && _riders.Count == 0)
            return;

        _riders = riders;
        _groupLayer.Features = riders.Select(r =>
        {
            var lost = r.State == GroupFreshnessState.Lost;
            return MapStyles.CreateRider(
                r.Latitude,
                r.Longitude,
                lost ? LostRiderColor : RiderColor(r.Color),
                r.Label,
                lost ? null : r.CourseDegrees,
                r.State == GroupFreshnessState.Stale ? 0.5f : 1f);
        }).ToList();
        _groupLayer.DataHasChanged();
        ShowRiderInfo();
    }

    private void SelectRiderAt(MPoint world)
    {
        var radius = RiderTapRadius * Map.Map.Navigator.Viewport.Resolution;
        _selectedRider = GroupMap.HitTest(
            _riders.Select(r =>
            {
                var point = MapStyles.ToMercator(r.Latitude, r.Longitude);
                return (r.Id, point.X, point.Y);
            }),
            world.X,
            world.Y,
            radius);
        MainThread.BeginInvokeOnMainThread(ShowRiderInfo);
    }

    private void ShowRiderInfo()
    {
        var rider = _riders.FirstOrDefault(r => r.Id == _selectedRider);
        RiderInfo.IsVisible = rider is not null;
        if (rider is null)
            _selectedRider = null;
        else
            RiderInfoLabel.Text = GroupMap.InfoText(rider, _self);
    }

    private static readonly Color LostRiderColor = Color.FromArgb(255, 0x8A, 0x94, 0x9E);

    private static Color RiderColor(int index) =>
        Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue($"GroupRider{index}", out var value) == true
        && value is Microsoft.Maui.Graphics.Color color
            ? Color.FromArgb(
                255, (int)(color.Red * 255), (int)(color.Green * 255), (int)(color.Blue * 255))
            : LostRiderColor;

    private void ShowGroupClicked(object? sender, EventArgs e)
    {
        var points = _riders.Select(r => (r.Latitude, r.Longitude)).ToList();
        if (_approximate is { } approximate)
            points.Add(approximate);
        else if (_hasFix)
            points.Add((_lastLat, _lastLon));

        if (GroupMap.Fit(points) is not { } bounds)
            return;

        var min = MapStyles.ToMercator(bounds.MinLatitude, bounds.MinLongitude);
        var max = MapStyles.ToMercator(bounds.MaxLatitude, bounds.MaxLongitude);

        _follow = false;
        _zoomedToGroup = true;
        _programmatic = true;
        try
        {
            Map.Map.Navigator.ZoomToBox(new MRect(min.X, min.Y, max.X, max.Y));
        }
        finally
        {
            _programmatic = false;
        }
    }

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
        // Coming back from the group view also restores the riding zoom.
        Center(MapStyles.ToMercator(lat, lon), InitialResolution, zoom: _zoomedToGroup && _approximate is null);
        _zoomedToGroup = false;
    }

    private async void LayersClicked(object? sender, EventArgs e) =>
        await Shell.Current.CurrentPage.DisplayAlertAsync("Katmanlar", "Harita: OpenStreetMap (© OpenStreetMap contributors).", "Tamam");
}
