using System.Globalization;
using System.Text;
using System.Xml;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Export;

/// <summary>One &lt;trk&gt; in a GPX file.</summary>
public sealed record GpxTrack(string Name, IReadOnlyList<LocationSample> Samples);

/// <summary>
/// GPX 1.1 writer. Numbers and times are always written with InvariantCulture (no decimal comma under tr-TR)
/// and times in UTC ISO 8601. Speed (m/s) goes into the Garmin TrackPointExtension v2 so Strava, Garmin and
/// OsmAnd can read it.
/// </summary>
public static class GpxWriter
{
    public const string GpxNamespace = "http://www.topografix.com/GPX/1/1";
    public const string TrackPointExtensionNamespace = "http://www.garmin.com/xmlschemas/TrackPointExtension/v2";
    private const string Creator = "MYG RideR";

    public static string Write(IEnumerable<GpxTrack> tracks, DateTimeOffset createdAt, bool includeSpeed = true)
    {
        var sb = new StringBuilder();
        using (var sw = new Utf8StringWriter(sb))
            Write(sw, tracks, createdAt, includeSpeed);
        return sb.ToString();
    }

    public static void Write(TextWriter output, IEnumerable<GpxTrack> tracks, DateTimeOffset createdAt, bool includeSpeed = true)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(tracks);

        var settings = new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false), CloseOutput = false };
        using var xml = XmlWriter.Create(output, settings);

        xml.WriteStartDocument();
        xml.WriteStartElement("gpx", GpxNamespace);
        xml.WriteAttributeString("version", "1.1");
        xml.WriteAttributeString("creator", Creator);
        if (includeSpeed)
            xml.WriteAttributeString("xmlns", "gpxtpx", null, TrackPointExtensionNamespace);

        xml.WriteStartElement("metadata", GpxNamespace);
        xml.WriteElementString("time", GpxNamespace, Time(createdAt));
        xml.WriteEndElement();

        foreach (var track in tracks)
        {
            xml.WriteStartElement("trk", GpxNamespace);
            xml.WriteElementString("name", GpxNamespace, track.Name);
            xml.WriteStartElement("trkseg", GpxNamespace);
            foreach (var s in track.Samples)
            {
                xml.WriteStartElement("trkpt", GpxNamespace);
                xml.WriteAttributeString("lat", Number(s.Latitude, "0.0000000"));
                xml.WriteAttributeString("lon", Number(s.Longitude, "0.0000000"));
                if (s.AltitudeMeters is { } ele)
                    xml.WriteElementString("ele", GpxNamespace, Number(ele, "0.0"));
                xml.WriteElementString("time", GpxNamespace, Time(s.Timestamp));
                if (includeSpeed && s.SpeedMetersPerSecond is { } speed)
                {
                    xml.WriteStartElement("extensions", GpxNamespace);
                    xml.WriteStartElement("gpxtpx", "TrackPointExtension", TrackPointExtensionNamespace);
                    xml.WriteElementString("gpxtpx", "speed", TrackPointExtensionNamespace, Number(speed, "0.00"));
                    xml.WriteEndElement();
                    xml.WriteEndElement();
                }
                xml.WriteEndElement();
            }
            xml.WriteEndElement();
            xml.WriteEndElement();
        }

        xml.WriteEndElement();
        xml.WriteEndDocument();
    }

    /// <summary>Track name shown in other apps, e.g. "Sürüş 19.12.2026 22:07" (local time of the start).</summary>
    public static string TrackName(DateTimeOffset startedAtLocal) =>
        "Sürüş " + startedAtLocal.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

    /// <summary>File name safe on Android/Windows, e.g. "MYG-RideR-20261219-2207.gpx".</summary>
    public static string FileName(DateTimeOffset startedAtLocal) =>
        "MYG-RideR-" + startedAtLocal.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".gpx";

    private static string Number(double value, string format) => value.ToString(format, CultureInfo.InvariantCulture);

    private static string Time(DateTimeOffset t) =>
        t.UtcDateTime.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    private sealed class Utf8StringWriter(StringBuilder sb) : StringWriter(sb, CultureInfo.InvariantCulture)
    {
        public override Encoding Encoding => new UTF8Encoding(false);
    }
}
