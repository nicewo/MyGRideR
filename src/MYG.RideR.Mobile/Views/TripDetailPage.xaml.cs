using Mapsui;
using Mapsui.Layers;
using MYG.RideR.Application.Trips;
using MYG.RideR.Mobile.Controls;
using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

[QueryProperty(nameof(TripId), "id")]
public partial class TripDetailPage : ContentPage
{
    private readonly TripDetailViewModel _viewModel;
    private readonly MemoryLayer _routeLayer = new() { Name = "Route", Style = null };
    private readonly LineChartDrawable _speedChart = new() { YUnit = "km/h", XUnit = "dk", LineColor = Color.FromArgb("#00BFFF") };
    private readonly LineChartDrawable _altitudeChart = new() { YUnit = "m", XUnit = "km", LineColor = Color.FromArgb("#35D0A6") };
    private MRect? _routeBox;
    private Guid _loadedId;

    public TripDetailPage(TripDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;

        Map.Map.BackColor = MapStyles.Background;
        Map.Map.Layers.Add(MapStyles.CreateBaseLayer());
        Map.Map.Layers.Add(_routeLayer);
        Map.Map.Navigator.RotationLock = true;
        Map.SizeChanged += (_, _) => ZoomToRoute();

        SpeedChart.Drawable = _speedChart;
        AltitudeChart.Drawable = _altitudeChart;
    }

    public string? TripId
    {
        set
        {
            if (Guid.TryParse(value, out var id) && id != _loadedId)
            {
                _loadedId = id;
                _ = LoadAsync(id);
            }
        }
    }

    private async Task LoadAsync(Guid id)
    {
        try
        {
            var detail = await _viewModel.LoadAsync(id);
            if (detail is null)
                return;

            ShowRoute(detail);
            _speedChart.Points = detail.SpeedOverTime;
            _altitudeChart.Points = detail.AltitudeOverDistance;
            SpeedChart.Invalidate();
            AltitudeChart.Invalidate();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private void ShowRoute(TripDetail detail)
    {
        if (!detail.HasRoute)
            return;

        var points = detail.Track.Select(p => (p.Lat, p.Lon)).ToArray();
        var start = detail.Track[0];
        var end = detail.Track[^1];
        _routeLayer.Features =
        [
            MapStyles.CreateRoute(points)!,
            MapStyles.CreateDot(start.Lat, start.Lon, MapStyles.StartGreen, 14),
            MapStyles.CreateDot(end.Lat, end.Lon, MapStyles.EndRed, 14)
        ];
        _routeLayer.DataHasChanged();

        var mercator = detail.Track.Select(p => MapStyles.ToMercator(p.Lat, p.Lon)).ToArray();
        var box = new MRect(mercator.Min(p => p.X), mercator.Min(p => p.Y), mercator.Max(p => p.X), mercator.Max(p => p.Y));
        _routeBox = box.Grow(Math.Max(Math.Max(box.Width, box.Height) * 0.1, 50));
        ZoomToRoute();
    }

    private void ZoomToRoute()
    {
        if (_routeBox is null || Map.Width <= 0 || Map.Height <= 0)
            return;

        Map.Map.Navigator.ZoomToBox(_routeBox, MBoxFit.Fit);
    }

    private async void BackClicked(object? sender, EventArgs e)
    {
        try
        {
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
