using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Trips;

public readonly record struct ChartPoint(double X, double Y);

public readonly record struct GeoPoint(double Lat, double Lon);

/// <summary>Everything the trip detail page draws, computed off the UI thread from a loaded trip.</summary>
public sealed record TripDetail(
    TripSummary Summary,
    double? MinAltitudeMeters,
    double? MaxAltitudeMeters,
    IReadOnlyList<GeoPoint> Track,
    IReadOnlyList<ChartPoint> SpeedOverTime,
    IReadOnlyList<ChartPoint> AltitudeOverDistance)
{
    public const int MaxTrackPoints = 2000;

    public bool HasRoute => Track.Count >= 2;

    public double? AltitudeRangeMeters =>
        MinAltitudeMeters is { } min && MaxAltitudeMeters is { } max ? max - min : null;

    /// <param name="maxChartPoints">Upper bound for each chart series; the max-speed sample is always kept.</param>
    public static TripDetail From(Trip trip, DateTimeOffset now, int maxChartPoints = TrackDecimator.DefaultMaxPoints)
    {
        ArgumentNullException.ThrowIfNull(trip);
        var samples = trip.Route.Samples;
        var summary = TripSummary.From(trip, now);

        // Cumulative distance (km) per sample, plus the max-speed sample index and altitude bounds.
        var cumulativeKm = new double[samples.Count];
        var parked = Enumerable.Range(0, samples.Count).Select(trip.Route.IsParkedAt).ToArray();
        var maxIndex = -1;
        var maxSpeed = double.MinValue;
        double? minAlt = null, maxAlt = null;
        for (var i = 0; i < samples.Count; i++)
        {
            var s = samples[i];
            if (i > 0)
                cumulativeKm[i] = trip.Route.CumulativeMeters[i] / 1000;

            if (!parked[i] && s.SpeedMetersPerSecond is { } v && v <= TrackingThresholds.MaxPlausibleSpeedMps && v > maxSpeed)
            {
                maxSpeed = v;
                maxIndex = i;
            }

            if (s.AltitudeMeters is { } alt)
            {
                minAlt = minAlt is { } a ? Math.Min(a, alt) : alt;
                maxAlt = maxAlt is { } b ? Math.Max(b, alt) : alt;
            }
        }

        // GPS wander while parked is not drawn; the first parked sample keeps the spot on the map.
        var trackIdx = Enumerable.Range(0, samples.Count).Where(i => !parked[i] || i == 0 || !parked[i - 1]).ToArray();
        var track = TrackDecimator.Indices(trackIdx.Length, MaxTrackPoints, Array.IndexOf(trackIdx, maxIndex))
            .Select(k => trackIdx[k])
            .Select(i => new GeoPoint(samples[i].Latitude, samples[i].Longitude))
            .ToArray();

        var speedIdx = Enumerable.Range(0, samples.Count).Where(i => samples[i].SpeedMetersPerSecond is not null).ToArray();
        var speedSeries = TrackDecimator.Indices(speedIdx.Length, maxChartPoints, Array.IndexOf(speedIdx, maxIndex))
            .Select(k => speedIdx[k])
            .Select(i => new ChartPoint(
                (samples[i].Timestamp - trip.StartedAt).TotalMinutes,
                parked[i] ? 0 : samples[i].SpeedMetersPerSecond!.Value * 3.6))
            .ToArray();

        var altIdx = Enumerable.Range(0, samples.Count).Where(i => samples[i].AltitudeMeters is not null).ToArray();
        var altSeries = TrackDecimator.Indices(altIdx.Length, maxChartPoints)
            .Select(k => altIdx[k])
            .Select(i => new ChartPoint(cumulativeKm[i], samples[i].AltitudeMeters!.Value))
            .ToArray();

        return new TripDetail(summary, minAlt, maxAlt, track, speedSeries, altSeries);
    }
}
