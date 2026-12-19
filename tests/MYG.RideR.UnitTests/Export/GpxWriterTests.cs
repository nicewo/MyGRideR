using System.Globalization;
using System.Xml.Linq;
using MYG.RideR.Application.Export;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Export;

public class GpxWriterTests
{
    private static readonly XNamespace Gpx = GpxWriter.GpxNamespace;
    private static readonly XNamespace Tpx = GpxWriter.TrackPointExtensionNamespace;
    private static readonly DateTimeOffset T0 = new(2026, 12, 19, 22, 7, 30, TimeSpan.FromHours(3));

    private static LocationSample S(int i, double? speed = 12.345, double? ele = 912.34) =>
        new(39.4242123 + i * 0.0001, 29.9833456 + i * 0.0001, T0.AddSeconds(i), speed, 4, ele);

    [Fact]
    public void Writes_valid_gpx_11_with_all_points()
    {
        var gpx = GpxWriter.Write([new GpxTrack("Sürüş", [S(0), S(1), S(2)])], T0);
        var doc = XDocument.Parse(gpx);

        Assert.Equal(Gpx + "gpx", doc.Root!.Name);
        Assert.Equal("1.1", doc.Root.Attribute("version")!.Value);
        Assert.Equal("Sürüş", doc.Root.Element(Gpx + "trk")!.Element(Gpx + "name")!.Value);
        Assert.Equal(3, doc.Descendants(Gpx + "trkpt").Count());
    }

    [Fact]
    public void Uses_dot_decimal_separator_under_turkish_culture()
    {
        var previous = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
        try
        {
            var gpx = GpxWriter.Write([new GpxTrack("x", [S(0)])], T0);
            var pt = XDocument.Parse(gpx).Descendants(Gpx + "trkpt").Single();

            Assert.Equal("39.4242123", pt.Attribute("lat")!.Value);
            Assert.Equal("29.9833456", pt.Attribute("lon")!.Value);
            Assert.Equal("912.3", pt.Element(Gpx + "ele")!.Value);
            Assert.Equal("12.35", pt.Descendants(Tpx + "speed").Single().Value);
            Assert.DoesNotContain(",", pt.ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = previous;
        }
    }

    [Fact]
    public void Times_are_utc_iso8601()
    {
        var gpx = GpxWriter.Write([new GpxTrack("x", [S(0)])], T0);
        var pt = XDocument.Parse(gpx).Descendants(Gpx + "trkpt").Single();

        Assert.Equal("2026-12-19T19:07:30Z", pt.Element(Gpx + "time")!.Value);
    }

    [Fact]
    public void Empty_trip_gives_empty_segment()
    {
        var doc = XDocument.Parse(GpxWriter.Write([new GpxTrack("boş", [])], T0));

        Assert.Single(doc.Descendants(Gpx + "trkseg"));
        Assert.Empty(doc.Descendants(Gpx + "trkpt"));
    }

    [Fact]
    public void Multiple_tracks_in_one_file()
    {
        var doc = XDocument.Parse(GpxWriter.Write(
            [new GpxTrack("a", [S(0)]), new GpxTrack("b", [S(1), S(2)])], T0));

        Assert.Equal(new[] { "a", "b" }, doc.Descendants(Gpx + "trk").Select(t => t.Element(Gpx + "name")!.Value));
    }

    [Fact]
    public void Optional_fields_are_omitted()
    {
        var doc = XDocument.Parse(GpxWriter.Write([new GpxTrack("x", [S(0, speed: null, ele: null)])], T0));
        var pt = doc.Descendants(Gpx + "trkpt").Single();

        Assert.Null(pt.Element(Gpx + "ele"));
        Assert.Null(pt.Element(Gpx + "extensions"));
    }

    [Fact]
    public void Speed_can_be_left_out()
    {
        var gpx = GpxWriter.Write([new GpxTrack("x", [S(0)])], T0, includeSpeed: false);

        Assert.DoesNotContain("TrackPointExtension", gpx);
        Assert.Null(XDocument.Parse(gpx).Descendants(Gpx + "extensions").FirstOrDefault());
    }

    [Fact]
    public void File_and_track_names_are_culture_independent()
    {
        Assert.Equal("MYG-RideR-20261219-2207.gpx", GpxWriter.FileName(T0));
        Assert.Equal("Sürüş 19.12.2026 22:07", GpxWriter.TrackName(T0));
    }
}
