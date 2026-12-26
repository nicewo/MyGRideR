using MYG.RideR.Application.Navigation;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

/// <summary>One rider on the map, at the last position received.</summary>
/// <param name="State">Lost also covers a rider who is not connected.</param>
public sealed record GroupMapMarker(
    Guid Id,
    int Color,
    string Name,
    double Latitude,
    double Longitude,
    double? CourseDegrees,
    double? SpeedMetersPerSecond,
    GroupFreshnessState State,
    string AgeText)
{
    /// <summary>Text under the dot; the age appears once the position is not current.</summary>
    public string Label => State == GroupFreshnessState.Current ? Name : $"{Name} · {AgeText}";
}

public readonly record struct GeoBounds(
    double MinLatitude, double MinLongitude, double MaxLatitude, double MaxLongitude);

/// <summary>What the dashboard map and badge show for a group snapshot.</summary>
public static class GroupMap
{
    private const double FitPadding = 0.2;
    private const double MinFitHalfSpanMeters = 150;
    private const double MetersPerDegree = 111_320;

    public static bool IsInGroup(GroupRideSnapshot snapshot) =>
        snapshot.Status is GroupStatus.Connected or GroupStatus.Reconnecting;

    /// <summary>Riders who stopped sharing or left have no marker.</summary>
    public static IReadOnlyList<GroupMapMarker> Markers(GroupRideSnapshot snapshot, DateTimeOffset now)
    {
        if (!IsInGroup(snapshot))
            return [];

        var markers = new List<GroupMapMarker>();
        foreach (var member in snapshot.Members)
        {
            if (!member.IsSharing || member.LastLocation is not { } location)
                continue;

            var age = now - location.Timestamp;
            markers.Add(new GroupMapMarker(
                member.Id,
                member.Color,
                member.Nickname,
                location.Latitude,
                location.Longitude,
                location.CourseDegrees,
                location.SpeedMetersPerSecond,
                member.IsConnected ? GroupFreshness.StateFor(age) : GroupFreshnessState.Lost,
                GroupFreshness.AgeText(age)));
        }

        return markers;
    }

    /// <summary>
    /// "Grup 4/5 · paylaşım açık": riders in touch out of all riders, this one included. A rider is out of
    /// touch when disconnected or when the shared position is too old. Null outside a group.
    /// </summary>
    public static string? BadgeText(GroupRideSnapshot snapshot, DateTimeOffset now)
    {
        if (!IsInGroup(snapshot))
            return null;

        var sharing = snapshot.IsSharing ? "paylaşım açık" : "paylaşım kapalı";
        if (snapshot.Status == GroupStatus.Reconnecting)
            return $"Grup yeniden bağlanıyor · {sharing}";

        var inTouch = 1 + snapshot.Members.Count(m => m.IsConnected
            && (!m.IsSharing
                || m.LastLocation is not { } location
                || GroupFreshness.StateFor(now - location.Timestamp) != GroupFreshnessState.Lost));

        return $"Grup {inTouch}/{snapshot.Members.Count + 1} · {sharing}";
    }

    /// <summary>Short text for a tapped marker. Unknown distance or speed is left out.</summary>
    public static string InfoText(GroupMapMarker marker, LocationSample? self)
    {
        var parts = new List<string> { marker.Name };
        if (self is not null)
        {
            var there = new LocationSample(marker.Latitude, marker.Longitude, self.Timestamp);
            parts.Add(RouteText.Distance(self.DistanceMetersTo(there)));
        }

        if (marker.SpeedMetersPerSecond is { } speed)
            parts.Add($"{(int)Math.Round(speed * 3.6)} km/sa");

        // An old speed must not read as the present one.
        if (marker.State != GroupFreshnessState.Current)
            parts.Add(marker.AgeText);

        return string.Join(" · ", parts);
    }

    /// <summary>Area with a margin around all points, never tighter than a few streets. Null without points.</summary>
    public static GeoBounds? Fit(IReadOnlyCollection<(double Latitude, double Longitude)> points)
    {
        if (points.Count == 0)
            return null;

        var minLat = points.Min(p => p.Latitude);
        var maxLat = points.Max(p => p.Latitude);
        var minLon = points.Min(p => p.Longitude);
        var maxLon = points.Max(p => p.Longitude);
        var lat = (minLat + maxLat) / 2;
        var lon = (minLon + maxLon) / 2;

        var minHalfLat = MinFitHalfSpanMeters / MetersPerDegree;
        var minHalfLon = minHalfLat / Math.Max(0.01, Math.Cos(lat * Math.PI / 180));
        var halfLat = Math.Max(minHalfLat, (maxLat - minLat) * (0.5 + FitPadding));
        var halfLon = Math.Max(minHalfLon, (maxLon - minLon) * (0.5 + FitPadding));

        return new GeoBounds(lat - halfLat, lon - halfLon, lat + halfLat, lon + halfLon);
    }

    /// <summary>The marker closest to a tap, within <paramref name="radius"/>; all in the same map units.</summary>
    public static Guid? HitTest(
        IEnumerable<(Guid Id, double X, double Y)> markers, double x, double y, double radius)
    {
        Guid? hit = null;
        var best = radius * radius;
        foreach (var marker in markers)
        {
            var distance = (marker.X - x) * (marker.X - x) + (marker.Y - y) * (marker.Y - y);
            if (distance <= best)
            {
                best = distance;
                hit = marker.Id;
            }
        }

        return hit;
    }
}
