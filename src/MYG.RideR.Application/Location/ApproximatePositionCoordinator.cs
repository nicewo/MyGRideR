using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Application.Location;

/// <summary>
/// Decides whether the approximate position is listened to and shown: only while the dashboard is active
/// and there is no recent GPS fix. Not thread safe; call it from the main thread.
/// </summary>
public sealed class ApproximatePositionCoordinator
{
    /// <summary>GPS must be silent this long before the approximate position takes over again.</summary>
    public static readonly TimeSpan GpsLostAfter = TimeSpan.FromSeconds(30);

    /// <summary>Older (cached) positions are not shown.</summary>
    public static readonly TimeSpan MaxAge = TimeSpan.FromMinutes(10);

    private readonly IApproximateLocationService _service;
    private readonly TimeProvider _timeProvider;
    private bool _active;
    private bool _listening;
    private long? _lastGpsFix;

    public ApproximatePositionCoordinator(IApproximateLocationService service, TimeProvider timeProvider)
    {
        _service = service;
        _timeProvider = timeProvider;
    }

    /// <summary>The approximate position to show, or null when GPS (or nothing) should be shown.</summary>
    public ApproximateLocation? Current { get; private set; }

    public event Action<ApproximateLocation?>? Changed;

    /// <summary>Active means: dashboard visible, app in the foreground and live GPS running.</summary>
    public void SetActive(bool active)
    {
        _active = active;
        Update();
    }

    public void ReportGpsFix()
    {
        _lastGpsFix = _timeProvider.GetTimestamp();
        Update();
    }

    /// <summary>Re-evaluates the decision; call periodically so a lost GPS signal is noticed.</summary>
    public void Update()
    {
        var gpsFresh = _lastGpsFix is { } last && _timeProvider.GetElapsedTime(last) <= GpsLostAfter;
        var wanted = _active && !gpsFresh;

        if (wanted && !_listening)
        {
            _listening = true;
            _service.ApproximateLocationChanged += OnApproximateLocation;
            // Start may deliver the last known position synchronously; on failure the next Update retries.
            if (!_service.Start())
                StopListening();
        }
        else if (!wanted && _listening)
        {
            StopListening();
            _service.Stop();
        }
    }

    private void StopListening()
    {
        _listening = false;
        _service.ApproximateLocationChanged -= OnApproximateLocation;
        if (Current is null)
            return;

        Current = null;
        Changed?.Invoke(null);
    }

    private void OnApproximateLocation(ApproximateLocation location)
    {
        if (!_listening || location.Age > MaxAge)
            return;

        Current = location;
        Changed?.Invoke(location);
    }
}
