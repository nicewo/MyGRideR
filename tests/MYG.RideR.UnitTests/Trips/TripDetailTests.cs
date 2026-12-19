using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Trips;

public sealed class TripDetailTests
{
    private static readonly DateTimeOffset T0 = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static Trip HourTrip(int samples, int peakAt)
    {
        var trip = Trip.Start(T0);
        for (var i = 0; i < samples; i++)
        {
            var speed = i == peakAt ? 30.0 : 10.0 + (i % 7);
            trip.AddSample(new LocationSample(41.0 + i * 1e-4, 29.0, T0.AddSeconds(i), speed, 5, 100 + i % 50));
        }
        trip.Complete(T0.AddSeconds(samples));
        return trip;
    }

    [Fact]
    public void Indices_SmallList_ReturnsAll()
    {
        Assert.Equal(new[] { 0, 1, 2, 3, 4 }, TrackDecimator.Indices(5, 600));
    }

    [Fact]
    public void Indices_LargeList_BoundedAndKeepsEndsAndPeak()
    {
        var idx = TrackDecimator.Indices(3600, 600, keepIndex: 1234);

        Assert.True(idx.Count <= 600);
        Assert.Equal(0, idx[0]);
        Assert.Equal(3599, idx[^1]);
        Assert.Contains(1234, idx);
        Assert.Equal(idx.Order().Distinct(), idx);
    }

    [Fact]
    public void From_HourTrip_ChartsBoundedAndKeepMaxSpeed()
    {
        var detail = TripDetail.From(HourTrip(3600, 1777), T0.AddHours(2));

        Assert.True(detail.SpeedOverTime.Count <= 600);
        Assert.True(detail.AltitudeOverDistance.Count <= 600);
        Assert.Contains(detail.SpeedOverTime, p => Math.Abs(p.Y - 108) < 1e-9);
        Assert.True(detail.HasRoute);
        Assert.True(detail.Track.Count <= TripDetail.MaxTrackPoints);
        Assert.Equal(49, detail.AltitudeRangeMeters);
    }

    [Fact]
    public void From_AltitudeSeries_DistanceIsMonotonic()
    {
        var detail = TripDetail.From(HourTrip(1000, 10), T0.AddHours(1));

        var xs = detail.AltitudeOverDistance.Select(p => p.X).ToArray();
        Assert.Equal(xs.Order(), xs);
        Assert.True(xs[^1] > 10); // ~11 km of 1e-4 deg steps
    }

    [Fact]
    public void From_TripWithoutSamples_IsEmptyAndDoesNotThrow()
    {
        var trip = Trip.Start(T0);
        trip.Complete(T0.AddMinutes(5));

        var detail = TripDetail.From(trip, T0.AddHours(1));

        Assert.False(detail.HasRoute);
        Assert.Empty(detail.Track);
        Assert.Empty(detail.SpeedOverTime);
        Assert.Empty(detail.AltitudeOverDistance);
        Assert.Null(detail.AltitudeRangeMeters);
    }
}
