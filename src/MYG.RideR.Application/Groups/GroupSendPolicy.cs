using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

/// <summary>Decides how often the own position goes to the relay (quota, docs/GroupRide.md).</summary>
public sealed class GroupSendPolicy(TimeProvider timeProvider)
{
    public static readonly TimeSpan FastInterval = TimeSpan.FromSeconds(5);
    public static readonly TimeSpan SlowInterval = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan StationaryInterval = TimeSpan.FromSeconds(30);

    private const double FastSpeedMps = 40 / 3.6;
    private const double StationarySpeedMps = 3 / 3.6;
    private const double StationaryMeters = 15;

    private LocationSample? _lastSent;
    private long _lastSentAt;

    public bool ShouldSend(LocationSample sample) =>
        _lastSent is null || timeProvider.GetElapsedTime(_lastSentAt) >= IntervalFor(_lastSent, sample);

    /// <summary>Call after the sample has actually been sent.</summary>
    public void MarkSent(LocationSample sample)
    {
        _lastSent = sample;
        _lastSentAt = timeProvider.GetTimestamp();
    }

    /// <summary>After a reconnect or a stop, so that the next sample goes out at once.</summary>
    public void Reset() => _lastSent = null;

    private static TimeSpan IntervalFor(LocationSample lastSent, LocationSample sample)
    {
        if (sample.SpeedMetersPerSecond is not { } speed || !double.IsFinite(speed))
            return lastSent.DistanceMetersTo(sample) < StationaryMeters ? StationaryInterval : SlowInterval;

        if (speed < StationarySpeedMps)
            return StationaryInterval;

        return speed >= FastSpeedMps ? FastInterval : SlowInterval;
    }
}
