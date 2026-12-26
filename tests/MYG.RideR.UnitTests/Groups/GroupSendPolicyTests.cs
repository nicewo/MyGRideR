using MYG.RideR.Application.Groups;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Groups;

public sealed class GroupSendPolicyTests
{
    private readonly ManualTimeProvider _time = new();

    private static LocationSample At(double? kmh, double latitude = 39) =>
        new(latitude, 30, DateTimeOffset.UnixEpoch, speedMetersPerSecond: kmh / 3.6);

    [Fact]
    public void FirstSample_AndAfterReset_IsSent()
    {
        var policy = new GroupSendPolicy(_time);
        Assert.True(policy.ShouldSend(At(50)));

        policy.MarkSent(At(50));
        Assert.False(policy.ShouldSend(At(50)));

        policy.Reset();
        Assert.True(policy.ShouldSend(At(50)));
    }

    [Theory]
    [InlineData(90.0, 5)]
    [InlineData(40.0, 5)]
    [InlineData(39.9, 10)]
    [InlineData(3.0, 10)]
    [InlineData(2.9, 30)]
    [InlineData(0.0, 30)]
    public void Interval_DependsOnSpeed(double kmh, int seconds) => AssertInterval(At(kmh), At(kmh), seconds);

    [Theory]
    [InlineData(0.0001, 30)] // about 11 m
    [InlineData(0.0002, 10)] // about 22 m
    public void WithoutSpeed_DisplacementDecides(double latitudeDelta, int seconds) =>
        AssertInterval(At(null), At(null, 39 + latitudeDelta), seconds);

    private void AssertInterval(LocationSample sent, LocationSample next, int seconds)
    {
        var policy = new GroupSendPolicy(_time);
        policy.MarkSent(sent);

        _time.Advance(seconds - 1);
        Assert.False(policy.ShouldSend(next));

        _time.Advance(1);
        Assert.True(policy.ShouldSend(next));
    }
}
