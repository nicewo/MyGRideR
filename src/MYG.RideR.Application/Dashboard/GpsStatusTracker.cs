namespace MYG.RideR.Application.Dashboard;

/// <summary>Holds the live GPS state over time and turns it into the top-bar status.</summary>
public sealed class GpsStatusTracker
{
    /// <summary>A held fix counts as lost when no sample arrives for this long (the feed delivers about 1 Hz).</summary>
    public static readonly TimeSpan FixLostAfter = TimeSpan.FromSeconds(10);

    private readonly TimeProvider _timeProvider;
    private GpsBlockReason _blockReason;
    private GpsQuality _quality = GpsQuality.NoFix;
    private long _searchStarted;
    private long _lastSample;

    public GpsStatusTracker(TimeProvider timeProvider)
    {
        _timeProvider = timeProvider;
        RestartSearch();
    }

    /// <summary>True while a fix is held, as of the last <see cref="Evaluate"/> or sample.</summary>
    public bool HasFix => _quality != GpsQuality.NoFix;

    public void RestartSearch()
    {
        _quality = GpsQuality.NoFix;
        _searchStarted = _timeProvider.GetTimestamp();
    }

    public void SetBlockReason(GpsBlockReason reason)
    {
        if (reason == _blockReason)
            return;

        _blockReason = reason;
        RestartSearch();
    }

    public void ReportSample(GpsQuality quality)
    {
        if (quality == GpsQuality.NoFix && HasFix)
            RestartSearch();

        _quality = quality;
        _lastSample = _timeProvider.GetTimestamp();
    }

    public GpsStatusDisplay Evaluate(bool hasApproximate = false)
    {
        if (HasFix && _timeProvider.GetElapsedTime(_lastSample) > FixLostAfter)
            RestartSearch();

        return GpsStatusPolicy.Resolve(_blockReason, _quality, _timeProvider.GetElapsedTime(_searchStarted), hasApproximate);
    }
}
