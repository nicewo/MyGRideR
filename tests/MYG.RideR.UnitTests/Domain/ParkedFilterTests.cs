using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Domain;

public sealed class ParkedFilterTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
    private const double MetersPerDegreeLat = 111_195;

    private static LocationSample At(double northMeters, int seconds, double speed) =>
        new(41 + northMeters / MetersPerDegreeLat, 29, T0.AddSeconds(seconds), speed, 10);

    // 1000 m at 10 m/s, then 30 min parked while the GPS wanders up to 150 m and reports false speeds.
    private static (Trip Trip, int Second) RideThenCoffee()
    {
        var trip = Trip.Start(T0);
        var t = 0;
        for (; t <= 100; t++)
            trip.AddSample(At(t * 10, t, 10));
        for (; t <= 220; t++)
            trip.AddSample(At(1000, t, 0));
        for (; t <= 1900; t++)
        {
            var phase = t % 120;
            var wander = phase < 60 ? phase * 2.5 : (120 - phase) * 2.5;
            trip.AddSample(At(1000 + wander, t, phase is > 20 and < 40 ? 15 : 0));
        }

        return (trip, t);
    }

    [Fact]
    public void Parked_WanderAddsNoDistance_NoMaximum_AndCountsAsStopped()
    {
        var (trip, t) = RideThenCoffee();
        var summary = TripSummary.From(trip, T0.AddSeconds(t));

        Assert.True(trip.Route.IsParked);
        Assert.InRange(trip.Route.DistanceMeters, 980, 1020);
        Assert.Equal(36, trip.MaximumSpeedKmh, 6);
        Assert.InRange(summary.StoppedDuration.TotalSeconds, t - 102, t - 98);
        Assert.InRange(summary.AverageSpeedKmh, 34, 36);
    }

    [Fact]
    public void LeavingAfterBreak_AddsTheWholeDeparture()
    {
        var (trip, t) = RideThenCoffee();
        for (var i = 1; i <= 100; i++)
            trip.AddSample(At(1000 + i * 10, t + i, 10));

        Assert.False(trip.Route.IsParked);
        Assert.InRange(trip.Route.DistanceMeters, 1980, 2020);
        Assert.False(trip.Route.IsParkedAt(trip.Route.Samples.Count - 1));
        Assert.True(trip.Route.IsParkedAt(1000));
    }

    [Fact]
    public void ShortRedLight_LosesNoDistance()
    {
        var trip = Trip.Start(T0);
        var t = 0;
        for (; t <= 50; t++)
            trip.AddSample(At(t * 10, t, 10));
        for (var i = 0; i < 40; i++, t++)
            trip.AddSample(At(500 + i % 2 * 12, t, 0));
        for (var i = 1; i <= 50; i++, t++)
            trip.AddSample(At(500 + i * 10, t, 10));

        Assert.False(trip.Route.IsParked);
        Assert.InRange(trip.Route.DistanceMeters, 980, 1020);
    }

    [Fact]
    public void Detail_DoesNotDrawWanderWhileParked()
    {
        var (trip, t) = RideThenCoffee();
        var detail = TripDetail.From(trip, T0.AddSeconds(t));

        Assert.True(detail.Track.Max(p => p.Lat) <= 41 + 1001 / MetersPerDegreeLat);
        Assert.True(detail.SpeedOverTime.Where(p => p.X > 3).All(p => p.Y == 0));
    }
}
