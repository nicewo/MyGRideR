namespace MYG.RideR.Core.Domain;

/// <summary>Samples First..Last (inclusive) were taken while parked.</summary>
public readonly record struct ParkedSpan(int First, int Last);

public sealed class Route
{
    private readonly List<LocationSample> _samples = [];
    private LocationSample? _anchor;
    private int _rejectedJumps;

    private readonly List<double> _cumulativeMeters = [];
    private readonly List<ParkedSpan> _parkedSpans = [];
    private int _stillStart = -1;
    private int _parkedStart = -1;
    private int _lastStill = -1;
    private int _outsideCount;
    private LocationSample? _parkedAt;

    public IReadOnlyList<LocationSample> Samples => _samples;

    public double DistanceMeters { get; private set; }

    /// <summary>Filtered distance after each sample; same length as <see cref="Samples"/>.</summary>
    public IReadOnlyList<double> CumulativeMeters => _cumulativeMeters;

    public bool IsParked => _parkedAt is not null;

    public bool IsParkedAt(int index)
    {
        if (IsParked && index >= _parkedStart)
            return true;

        foreach (var span in _parkedSpans)
        {
            if (index >= span.First && index <= span.Last)
                return true;
        }

        return false;
    }

    public void Add(LocationSample sample)
    {
        ArgumentNullException.ThrowIfNull(sample);

        if (_samples.Count > 0)
        {
            var last = _samples[^1];
            if (sample.Timestamp < last.Timestamp)
                throw new ArgumentException("Sample is older than the last recorded sample.", nameof(sample));

        }

        _samples.Add(sample);
        Track(sample);
        _cumulativeMeters.Add(DistanceMeters);
    }

    private void Track(LocationSample sample)
    {
        var index = _samples.Count - 1;
        var still = sample.SpeedMetersPerSecond is { } speed && speed < TrackingThresholds.StopSpeedMps;

        if (_parkedAt is { } spot)
        {
            TrackParked(spot, sample, index, still);
            return;
        }

        if (!still)
        {
            _stillStart = -1;
            UpdateDistance(sample);
            return;
        }

        if (_stillStart < 0)
        {
            _stillStart = index;
            UpdateDistance(sample);
            return;
        }

        // Standing still: position changes are GPS wander, not distance.
        if ((sample.Timestamp - _samples[_stillStart].Timestamp).TotalSeconds < TrackingThresholds.ParkedAfterSeconds)
            return;

        _parkedAt = _anchor ?? _samples[_stillStart];
        _parkedStart = _stillStart;
        _lastStill = index;
        _outsideCount = 0;
    }

    // While parked nothing is added, even if the GPS reports speed. Once the bike is really away, the straight line
    // from the spot is added in one go, so the wander is dropped but the departure is not lost.
    private void TrackParked(LocationSample spot, LocationSample sample, int index, bool still)
    {
        if (still)
            _lastStill = index;

        if (sample.AccuracyMeters is { } acc && acc > TrackingThresholds.MaxAccuracyMeters)
            return;

        var away = spot.DistanceMetersTo(sample);
        _outsideCount = away > TrackingThresholds.ParkedRadiusMeters ? _outsideCount + 1 : 0;
        if (still || _outsideCount < TrackingThresholds.DepartureSampleCount)
            return;

        DistanceMeters += away;
        _anchor = sample;
        _rejectedJumps = 0;
        _parkedSpans.Add(new ParkedSpan(_parkedStart, _lastStill));
        _parkedAt = null;
        _parkedStart = -1;
        _stillStart = -1;
    }

    private void UpdateDistance(LocationSample sample)
    {
        if (sample.AccuracyMeters is { } acc && acc > TrackingThresholds.MaxAccuracyMeters)
            return;

        if (_anchor is null)
        {
            _anchor = sample;
            return;
        }

        var d = _anchor.DistanceMetersTo(sample);
        var dt = (sample.Timestamp - _anchor.Timestamp).TotalSeconds;

        var minSegment = Math.Max(
            TrackingThresholds.MinSegmentMeters,
            Math.Max(_anchor.AccuracyMeters ?? 0, sample.AccuracyMeters ?? 0));
        if (d < minSegment)
            return;

        if (dt > 0 && d / dt > TrackingThresholds.MaxPlausibleSpeedMps)
        {
            _rejectedJumps++;
            if (_rejectedJumps >= TrackingThresholds.JumpReanchorCount)
            {
                _anchor = sample;
                _rejectedJumps = 0;
            }
            return;
        }

        DistanceMeters += d;
        _anchor = sample;
        _rejectedJumps = 0;
    }
}
