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
    public static readonly Color NavigationColor = Color.FromArgb(255, 0xB5, 0x7B, 0xFF); // planned route
    public static readonly Color NeonBlue =Color.FromArgb(255, 0, 191, 255);
    public static readonly Color StartGreen = Color.FromArgb(255, 0x35, 0xD0, 0xA6);
    public static readonly Color EndRed = Color.FromArgb(255, 0xFF, 0x4D, 0x4D);

    /// <summary>Client with the disk tile cache; set once at startup by MauiProgram.</summary>
    public static HttpClient? TileClient { get; set; }

    public static TileLayer CreateBaseLayer()
    {
        // CARTO now requires an API key; OSM with an identifying User-Agent, dimmed over the dark background.
        var osm = Mapsui.Tiling.OpenStreetMap.CreateTileLayer($"MYG-RideR/{AppInfo.VersionString}");
        if (TileClient is not null)
            osm = new TileLayer(osm.TileSource, httpClient: TileClient) { Name = osm.Name };
        osm.Opacity = 0.55;
        return osm;
    }

    public static MPoint ToMercator(double lat, double lon)
    {
        var (x, y) = SphericalMercator.FromLonLat(lon, lat);
        return new MPoint(x, y);
    }

    public static IFeature? CreateRoute(
        IReadOnlyList<(double Lat, double Lon)> points,
        Color? color = null,
        double width = 4)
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
        feature.Styles.Add(new VectorStyle { Line = new Pen(color ?? RouteColor, width) });
        return feature;
    }

    public static PointFeature CreateFadedDot(double lat, double lon)
    {
        var feature = CreateDot(lat, lon, NeonBlue);
        foreach (var style in feature.Styles.OfType<SymbolStyle>())
            style.Opacity = 0.5f;
        return feature;
    }

    public static IFeature CreateAccuracyCircle(double lat, double lon, double radiusMeters)
    {
        const int Segments = 64;
        var center = ToMercator(lat, lon);
        var radius = ToMercatorLength(lat, radiusMeters);

        var ring = new Coordinate[Segments + 1];
        for (var i = 0; i < Segments; i++)
        {
            var angle = 2 * Math.PI * i / Segments;
            ring[i] = new Coordinate(center.X + radius * Math.Cos(angle), center.Y + radius * Math.Sin(angle));
        }

        ring[Segments] = ring[0];

        var feature = new GeometryFeature(new Polygon(new LinearRing(ring)));
        feature.Styles.Add(new VectorStyle
        {
            Fill = new Brush(Color.FromArgb(45, NeonBlue.R, NeonBlue.G, NeonBlue.B)),
            Outline = new Pen(Color.FromArgb(120, NeonBlue.R, NeonBlue.G, NeonBlue.B), 1)
        });
        return feature;
    }

    /// <summary>Resolution (mercator units per view unit) at which the circle fits the view.</summary>
    public static double ResolutionToFit(double lat, double radiusMeters, double viewSize, double minResolution)
    {
        var size = viewSize > 0 ? viewSize : 200; // not laid out yet
        return Math.Max(minResolution, ToMercatorLength(lat, radiusMeters) * 2.4 / size);
    }

    // Web mercator stretches lengths by 1/cos(latitude).
    private static double ToMercatorLength(double lat, double meters) =>
        meters / Math.Max(0.01, Math.Cos(lat * Math.PI / 180));

    /// <summary>Another rider: dot, heading arrow and name. Stale is faded; lost arrives already grey.</summary>
    public static PointFeature CreateRider(
        double lat, double lon, Color color, string label, double? courseDeg, float opacity)
    {
        var feature = new PointFeature(ToMercator(lat, lon));
        if (courseDeg is { } course)
        {
            // The offset is applied in the rotated frame, so "up" always points along the heading.
            feature.Styles.Add(new SymbolStyle
            {
                SymbolType = SymbolType.Triangle,
                SymbolScale = 0.4,
                SymbolRotation = course,
                Offset = new Offset(0, 40),
                Fill = new Brush(color),
                Outline = new Pen(Color.White, 1),
                Opacity = opacity
            });
        }

        feature.Styles.Add(new SymbolStyle
        {
            SymbolType = SymbolType.Ellipse,
            SymbolScale = 14 / 32.0,
            Fill = new Brush(color),
            Outline = new Pen(Color.White, 2),
            Opacity = opacity
        });
        // Positive label offsets go down; far enough to clear an arrow pointing south.
        feature.Styles.Add(new LabelStyle
        {
            Text = label,
            ForeColor = Color.White,
            BackColor = new Brush(Color.FromArgb(200, Background.R, Background.G, Background.B)),
            VerticalAlignment = LabelStyle.VerticalAlignmentEnum.Top,
            Offset = new Offset(0, 24),
            CollisionDetection = false,
            Opacity = opacity
        });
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
