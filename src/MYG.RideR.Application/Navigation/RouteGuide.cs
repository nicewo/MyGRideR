using MYG.RideR.Application.Abstractions;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Navigation;

/// <summary>What the turn card shows.</summary>
public sealed record TurnCardState(string Arrow, string Instruction, string Street, string Remaining);

/// <summary>
/// Route following: turn card, spoken warnings, rerouting and arrival. Fed with GPS samples only
/// (never the approximate position). It does not start or stop recording.
/// </summary>
public sealed class RouteGuide
{
    public const double FarWarningMeters = 300;
    public const double NearWarningMeters = 50;
    public const double ArrivalMeters = 30;
    public static readonly TimeSpan OffRouteDelay = TimeSpan.FromSeconds(10);
    public static readonly TimeSpan RerouteInterval = TimeSpan.FromSeconds(30);

    // Closer than this at first sight, only the near warning is spoken.
    private const double FarWarningMinimumMeters = 100;
    private static readonly TimeSpan MaxSampleGap = TimeSpan.FromSeconds(10);

    private readonly NavigationSession _session;
    private readonly INavigationService _service;
    private readonly object _lock = new();

    private ActiveRoute? _route;
    private RouteTracker? _tracker;
    private TurnCardState? _card;
    private int _farWarned = -1;
    private int _nearWarned = -1;
    private DateTimeOffset? _offSince;
    private DateTimeOffset? _lastOffSample;
    private DateTimeOffset? _lastReroute;
    private bool _rerouting;

    public RouteGuide(NavigationSession session, INavigationService service)
    {
        _session = session;
        _service = service;
    }

    /// <summary>The card or the route changed. May be raised on any thread.</summary>
    public event Action? Changed;

    /// <summary>Null when there is no route, or no GPS position for it yet.</summary>
    public TurnCardState? Card
    {
        get
        {
            lock (_lock)
                return ReferenceEquals(_route, _session.Route) ? _card : null;
        }
    }

    /// <summary>The last started reroute request.</summary>
    public Task Rerouting { get; private set; } = Task.CompletedTask;

    /// <returns>The text to speak, or null.</returns>
    public string? Update(LocationSample sample)
    {
        if (sample.AccuracyMeters is { } accuracy && accuracy > TrackingThresholds.MaxAccuracyMeters)
            return null;

        string? speech = null;
        var position = new GeoPoint(sample.Latitude, sample.Longitude);
        lock (_lock)
        {
            var route = _session.Route;
            if (!ReferenceEquals(route, _route))
                Follow(route);
            else if (route is null)
                return null;

            if (route is not null && _tracker is not null)
            {
                var progress = _tracker.Update(position);
                if (progress.OnRoute && progress.RemainingMeters <= ArrivalMeters)
                {
                    _session.Route = null;
                    Follow(null);
                    speech = TurnText.ArrivedSpeech;
                }
                else
                {
                    _card = CardFor(progress);
                    if (progress.OnRoute)
                    {
                        _offSince = null;
                        speech = Warning(progress);
                    }
                    else
                    {
                        CheckReroute(route, position, sample.Timestamp);
                    }
                }
            }
        }

        Changed?.Invoke();
        return speech;
    }

    private void Follow(ActiveRoute? route)
    {
        _route = route;
        _tracker = route is null ? null : new RouteTracker(route.Route);
        _card = null;
        _farWarned = _nearWarned = -1;
        _offSince = null;
    }

    private static TurnCardState CardFor(RouteProgress progress)
    {
        var remaining = $"{RouteText.Distance(progress.RemainingMeters)} kaldı";
        if (!progress.OnRoute)
            return new TurnCardState("↑", "Rotanın dışındasınız", string.Empty, remaining);

        return progress.Maneuver is { } maneuver
            ? new TurnCardState(
                TurnText.Arrow(maneuver),
                TurnText.Instruction(maneuver, progress.ManeuverMeters),
                maneuver.Street,
                remaining)
            : new TurnCardState("↑", "Rotayı izleyin", string.Empty, remaining);
    }

    private string? Warning(RouteProgress progress)
    {
        if (progress.Maneuver is not { } maneuver)
            return null;

        var index = progress.ManeuverIndex;
        var meters = progress.ManeuverMeters;
        if (meters <= NearWarningMeters)
        {
            if (_nearWarned == index)
                return null;
            _nearWarned = _farWarned = index;
        }
        else
        {
            if (meters > FarWarningMeters || meters < FarWarningMinimumMeters || _farWarned == index)
                return null;
            _farWarned = index;
        }

        return TurnText.Speech(maneuver, meters);
    }

    private void CheckReroute(ActiveRoute route, GeoPoint position, DateTimeOffset now)
    {
        // A gap in the samples does not count as time spent off the route.
        if (_offSince is null || now - _lastOffSample > MaxSampleGap)
            _offSince = now;
        _lastOffSample = now;

        if (_rerouting
            || now - _offSince < OffRouteDelay
            || _lastReroute is { } last && now - last < RerouteInterval)
        {
            return;
        }

        _rerouting = true;
        _lastReroute = now;
        Rerouting = RerouteAsync(route, position);
    }

    private async Task RerouteAsync(ActiveRoute old, GeoPoint from)
    {
        var replaced = false;
        try
        {
            var target = old.Target ?? old.Route.Points[^1];
            // Task.Run: the request must not start while the caller holds the lock.
            var route = await Task.Run(() => _service.GetRouteAsync(from, target)).ConfigureAwait(false);
            lock (_lock)
            {
                // Closed or replaced by the rider while waiting: drop the answer.
                if (ReferenceEquals(_session.Route, old))
                {
                    _session.Route = new ActiveRoute(old.Destination, route, false)
                    {
                        Target = target,
                        IsReroute = true
                    };
                    Follow(_session.Route);
                    replaced = true;
                }
            }
        }
        catch (Exception ex)
        {
            // No internet or server trouble: the old route stays, without a message.
            System.Diagnostics.Debug.WriteLine(ex);
        }
        finally
        {
            lock (_lock)
                _rerouting = false;
        }

        if (replaced)
            Changed?.Invoke();
    }
}
