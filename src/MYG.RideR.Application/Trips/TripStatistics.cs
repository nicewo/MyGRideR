using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Trips;

public sealed record TripStatistics(
    int TripCount,
    double TotalDistanceKm,
    TimeSpan TotalDuration,
    double AverageSpeedKmh,
    double MaximumSpeedKmh)
{
    public static TripStatistics Aggregate(IEnumerable<TripHeader> headers, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(headers);

        var count = 0;
        var distance = 0.0;
        var duration = TimeSpan.Zero;
        var stopped = TimeSpan.Zero;
        var max = 0.0;

        foreach (var h in headers)
        {
            count++;
            distance += h.DistanceKm;
            duration += h.Duration(now);
            stopped += h.StoppedDuration;
            max = Math.Max(max, h.MaximumSpeedKmh);
        }

        var average = TripSummary.MovingAverageKmh(distance, duration, stopped, max);
        return new TripStatistics(count, distance, duration, average, max);
    }

    public static TripStatistics Aggregate(IEnumerable<Trip> trips, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(trips);

        var count = 0;
        var distance = 0.0;
        var duration = TimeSpan.Zero;
        var stopped = TimeSpan.Zero;
        var max = 0.0;

        foreach (var trip in trips)
        {
            count++;
            distance += trip.DistanceKm;
            duration += trip.Duration(now);
            stopped += TripSummary.StoppedDurationOf(trip, now);
            max = Math.Max(max, trip.MaximumSpeedKmh);
        }

        var average = TripSummary.MovingAverageKmh(distance, duration, stopped, max);
        return new TripStatistics(count, distance, duration, average, max);
    }
}
