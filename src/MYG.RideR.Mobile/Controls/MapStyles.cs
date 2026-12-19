using Mapsui;
using Mapsui.Layers;
using Mapsui.Nts;
using Mapsui.Projections;
using Mapsui.Styles;
using Mapsui.Tiling.Layers;
using NetTopologySuite.Geometries;
using Brush = Mapsui.Styles.Brush;
using Color = Mapsui.Styles.Color;
using Pen = Mapsui.Styles.Pen;

namespace MYG.RideR.Mobile.Controls;

/// <summary>Shared map look: dimmed OSM base layer, orange route line, dot markers.</summary>
public static class MapStyles
{
    public static readonly Color Background = Color.FromArgb(255, 0x0D, 0x13, 0x1A);
    public static readonly Color RouteColor = Color.FromArgb(255, 255, 138, 0); // #FF8A00
    public static readonly Color NeonBlue = Color.FromArgb(255, 0, 191, 255);
    public static readonly Color StartGreen = Color.FromArgb(255, 0x35, 0xD0, 0xA6);
    public static readonly Color EndRed = Color.FromArgb(255, 0xFF, 0x4D, 0x4D);

    public static TileLayer CreateBaseLayer()
    {
        // CARTO now requires an API key; OSM with an identifying User-Agent, dimmed over the dark background.
        var osm = Mapsui.Tiling.OpenStreetMap.CreateTileLayer("MYG-RideR/1.0");
        osm.Opacity = 0.55;
        return osm;
    }

    public static MPoint ToMercator(double lat, double lon)
    {
        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        return new MPoint(x, y);
    }

    public static IFeature? CreateRoute(IReadOnlyList<(double Lat, double Lon)> points)
    {
        if (points.Count < 2)
            return null;

        var coordinates = points
            .Select(p =>
            {
                var (x, y) = SphericalMercator.FromLonLat(p.Lon, p.Lat);
                return new Coordinate(x, y);
            })
            .ToArray();

        var feature = new GeometryFeature(new LineString(coordinates));
        feature.Styles.Add(new VectorStyle { Line = new Pen(RouteColor, 4) });
        return feature;
    }

    public static PointFeature CreateDot(double lat, double lon, Color fill, double sizePx = 10)
    {
        var feature = new PointFeature(ToMercator(lat, lon));
        feature.Styles.Add(new SymbolStyle
        {
            SymbolType = SymbolType.Ellipse,
            SymbolScale = sizePx / 32.0,
            Fill = new Brush(fill),
            Outline = new Pen(Color.White, 2)
        });
        return feature;
    }
}
