using MYG.RideR.Application.Dashboard;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Dashboard;

public sealed class SpeedAlertMonitorTests
{
    private const int Limit = 90;
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);
    private readonly SpeedAlertMonitor _monitor = new();

    private bool Feed(int second, double? kmh, double? accuracy = 5) =>
        _monitor.ShouldAlert(new LocationSample(39, 29, Start.AddSeconds(second), kmh / 3.6, accuracy), Limit);

    [Fact]
    public void SingleSpikeDoesNotAlert()
    {
        Assert.False(Feed(0, 80));
        Assert.False(Feed(1, 130));
        Assert.False(Feed(2, 80));
        Assert.False(Feed(3, 130));
    }

    [Fact]
    public void TwoConsecutiveSamplesAboveLimitAlert()
    {
        Assert.False(Feed(0, 95));
        Assert.True(Feed(1, 95));
    }

    [Fact]
    public void RepeatsAtMostEveryThirtySeconds()
    {
        Feed(0, 95);
        Assert.True(Feed(1, 95));
        Assert.False(Feed(2, 95));
        Assert.False(Feed(30, 95));
        Assert.True(Feed(31, 95));
    }

    [Fact]
    public void StaysArmedInsideHysteresisBand()
    {
        Feed(0, 95);
        Assert.True(Feed(1, 95));
        Assert.False(Feed(2, 87));
        Assert.False(Feed(3, 95));
        Assert.False(Feed(4, 95));
    }

    [Fact]
    public void DroppingBelowHysteresisRearms()
    {
        Feed(0, 95);
        Assert.True(Feed(1, 95));
        Assert.False(Feed(2, 84));
        Assert.False(Feed(3, 95));
        Assert.True(Feed(4, 95));
    }

    [Theory]
    [InlineData(95.0, 26.0)]
    [InlineData(null, 5.0)]
    public void InaccurateOrSpeedlessSamplesAreIgnored(double? kmh, double accuracy)
    {
        Assert.False(Feed(0, 95));
        Assert.False(Feed(1, kmh, accuracy));
        Assert.True(Feed(2, 95));
    }

    [Fact]
    public void OptionsCoverRangeAndNormalizeStoredValues()
    {
        Assert.Equal(30, SpeedAlertOptions.Limits[0]);
        Assert.Equal(35, SpeedAlertOptions.Limits[1]);
        Assert.Equal(200, SpeedAlertOptions.Limits[^1]);
        Assert.Equal(30, SpeedAlertOptions.Normalize(0));
        Assert.Equal(95, SpeedAlertOptions.Normalize(93));
        Assert.Equal("Hız sınırı aşıldı. 95", SpeedAlertOptions.SpokenText(95.2));
    }
}
