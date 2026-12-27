using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Trips;

public sealed class MovingAverageSpeedTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 27, 12, 0, 0, TimeSpan.Zero);

    // 60 km/h for 30 min (30 km), then parked for 30 min.
    private static TripHeader RideWithBreak() =>
        new(Guid.NewGuid(), T0, T0.AddHours(1), 30, 80, TimeSpan.FromMinutes(30), null);

    [Fact]
    public void Statistics_ExcludeStopsFromAverage_ButKeepTotalDuration()
    {
        var stats = TripStatistics.Aggregate(new[] { RideWithBreak() }, T0.AddHours(2));

        Assert.Equal(60, stats.AverageSpeedKmh, 6);
        Assert.Equal(TimeSpan.FromHours(1), stats.TotalDuration);
    }

    [Fact]
    public void Summary_AverageDoesNotDropWhileParked()
    {
        var trip = Trip.Start(T0);
        for (var i = 0; i <= 60; i++)
            trip.AddSample(new LocationSample(39 + i * 0.0015, 29, T0.AddSeconds(i * 10), speedMetersPerSecond: 16.7));
        trip.AddSample(new LocationSample(39 + 60 * 0.0015, 29, T0.AddSeconds(610), speedMetersPerSecond: 0));

        var arriving = TripSummary.From(trip, T0.AddSeconds(610)).AverageSpeedKmh;
        var afterBreak = TripSummary.From(trip, T0.AddMinutes(40)).AverageSpeedKmh;

        Assert.InRange(arriving, 50, 61);
        Assert.Equal(arriving, afterBreak, 6);
    }

    [Fact]
    public void Summary_NeverMoved_IsZero()
    {
        var trip = Trip.Start(T0);
        trip.AddSample(new LocationSample(39, 29, T0, speedMetersPerSecond: 0));

        Assert.Equal(0, TripSummary.From(trip, T0.AddMinutes(5)).AverageSpeedKmh);
    }
}
