using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.UnitTests.Dashboard;

public sealed class GpsStatusTrackerTests
{
    private readonly ManualTime _time = new();

    [Fact]
    public void Searching_TurnsIntoWeakSignalAfterSixtySeconds()
    {
        var tracker = new GpsStatusTracker(_time);
        Assert.Equal("Uydu aranıyor", tracker.Evaluate().Text);

        _time.Advance(61);

        Assert.Equal("Sinyal zayıf, açık alana çık", tracker.Evaluate().Text);
    }

    [Fact]
    public void LostFix_GoesBackToSearching()
    {
        var tracker = new GpsStatusTracker(_time);
        _time.Advance(120);
        tracker.ReportSample(GpsQuality.Good);
        Assert.Equal("GPS iyi", tracker.Evaluate().Text);

        _time.Advance(11);

        Assert.Equal("Uydu aranıyor", tracker.Evaluate().Text);
        Assert.False(tracker.HasFix);
    }

    [Fact]
    public void RecentSample_KeepsTheFix()
    {
        var tracker = new GpsStatusTracker(_time);
        tracker.ReportSample(GpsQuality.Fair);

        _time.Advance(10);

        Assert.Equal("GPS zayıf", tracker.Evaluate().Text);
    }

    [Fact]
    public void Unblocking_RestartsTheSearchClock()
    {
        var tracker = new GpsStatusTracker(_time);
        tracker.SetBlockReason(GpsBlockReason.LocationOff);
        _time.Advance(300);
        Assert.Equal("Konum kapalı", tracker.Evaluate().Text);

        tracker.SetBlockReason(GpsBlockReason.None);

        Assert.Equal("Uydu aranıyor", tracker.Evaluate().Text);
    }

    [Fact]
    public void ApproximatePosition_IsNamedUntilTheFixArrives()
    {
        var tracker = new GpsStatusTracker(_time);
        _time.Advance(120);
        Assert.Equal("Yaklaşık konum · uydu aranıyor", tracker.Evaluate(hasApproximate: true).Text);

        tracker.ReportSample(GpsQuality.Good);

        Assert.Equal("GPS iyi", tracker.Evaluate(hasApproximate: true).Text);
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(int seconds) => _ticks += seconds * TimeSpan.TicksPerSecond;
    }
}
