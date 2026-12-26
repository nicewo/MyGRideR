using MYG.RideR.Application.Abstractions;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Groups;

/// <summary>
/// One background loop per group connects, reconnects and is the only sender of locations. The location
/// feed only leaves its newest sample here, so a slow network cannot build a queue. Never logs.
/// </summary>
public sealed class GroupRideService : IGroupRideService
{
    private static readonly TimeSpan SendTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan WelcomeTimeout = TimeSpan.FromSeconds(15);
    private const double FirstRetrySeconds = 2;
    private const double MaxRetrySeconds = 60;
    private const double RetryJitter = 0.2;

    private readonly ILiveLocationFeed _feed;
    private readonly IGroupRelayClient _relay;
    private readonly GroupRelayOptions _options;
    private readonly TimeProvider _time;
    private readonly Func<double> _random;
    private readonly IGroupKeepAlive _keepAlive;

    // _gate serialises the public operations; _lock guards the fields and is never held across an await.
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly object _lock = new();
    private Session? _session;
    private GroupStatus _status;
    private GroupProblem _problem;
    private int _leaveCount;

    /// <param name="random">0..1, for the reconnect jitter.</param>
    public GroupRideService(
        ILiveLocationFeed feed,
        IGroupRelayClient relay,
        GroupRelayOptions options,
        TimeProvider time,
        IGroupKeepAlive keepAlive,
        Func<double>? random = null)
    {
        _keepAlive = keepAlive;
        _feed = feed;
        _relay = relay;
        _options = options;
        _time = time;
        _random = random ?? Random.Shared.NextDouble;
        _feed.SampleReceived += OnSample;
        _relay.MessageReceived += OnMessage;
        _relay.Disconnected += OnDisconnected;
    }

    public event Action? Changed;

    public bool IsAvailable => _options.IsEnabled;

    public GroupRideSnapshot Current
    {
        get
        {
            lock (_lock)
            {
                var session = _status is GroupStatus.Off or GroupStatus.Ended ? null : _session;
                return new GroupRideSnapshot(
                    _status,
                    _problem,
                    session?.Code,
                    session?.ExpiresAt,
                    session?.Sharing ?? false,
                    session is null ? [] : Array.AsReadOnly(session.Members.Members.ToArray()));
            }
        }
    }

    public Task<GroupProblem> CreateAsync(string nickname, int color, CancellationToken cancellationToken = default) =>
        EnterAsync(null, nickname, color, cancellationToken);

    public Task<GroupProblem> JoinAsync(
        string code, string nickname, int color, CancellationToken cancellationToken = default) =>
        GroupCode.TryNormalize(code, out var normalized)
            ? EnterAsync(normalized, nickname, color, cancellationToken)
            : Task.FromResult(GroupProblem.InvalidCode);

    public async Task<GroupProblem> StartSharingAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            Session? session;
            lock (_lock)
            {
                session = ActiveSession();
                if (session is null)
                    return GroupProblem.NotInGroup;
                if (session.Sharing)
                    return GroupProblem.None;
            }

            try
            {
                if (!await _feed.AcquireAsync(cancellationToken))
                    return GroupProblem.LocationUnavailable;
            }
            catch (Exception)
            {
                return GroupProblem.LocationUnavailable;
            }

            // After the feed: a location service needs the permission already granted. The user has just
            // pressed the button, so the app is in front; reconnecting never comes through here.
            try
            {
                await _keepAlive.StartAsync(CancellationToken.None);
            }
            catch (Exception)
            {
                await ReleaseFeedAsync();
                return GroupProblem.BackgroundUnavailable;
            }

            var started = false;
            lock (_lock)
            {
                // The group may have ended or been left while the location service was starting.
                if (ActiveSession() == session)
                {
                    session.Sharing = started = true;
                    session.StopPending = false;
                    session.Latest = _feed.LatestSample;
                    session.Policy.Reset();
                    session.Signal();
                }
            }

            if (!started)
            {
                await ReleaseSharingAsync();
                return GroupProblem.NotInGroup;
            }

            RaiseChanged();
            return GroupProblem.None;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StopSharingAsync()
    {
        await _gate.WaitAsync();
        try
        {
            lock (_lock)
            {
                var session = _session;
                if (session is null || !session.Sharing)
                    return;

                session.Sharing = false;
                session.Latest = null;
                session.StopPending = true;
                session.Signal();
            }

            await ReleaseSharingAsync();
            RaiseChanged();
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task LeaveAsync()
    {
        Session? current;
        lock (_lock)
        {
            _leaveCount++;
            current = _session;
            if (current is not null)
                current.Left = true;
        }

        // Before the gate, so that a connection attempt in progress gives up at once.
        current?.Cancellation.Cancel();

        await _gate.WaitAsync();
        try
        {
            await CloseSessionAsync();
        }
        finally
        {
            _gate.Release();
        }
    }

    private async Task<GroupProblem> EnterAsync(
        string? code, string nickname, int color, CancellationToken cancellationToken)
    {
        if (!IsAvailable)
            return GroupProblem.Unavailable;

        var session = new Session(_time);
        var cleaned = GroupProtocol.CleanNickname(nickname);
        if (cleaned is null || GroupProtocol.Hello(session.Id, session.Key, cleaned, color) is not { } hello)
            return GroupProblem.InvalidNickname;
        session.Hello = hello;
        session.Code = code;

        int leaveCount;
        lock (_lock)
            leaveCount = _leaveCount;

        await _gate.WaitAsync(CancellationToken.None);
        try
        {
            await CloseSessionAsync();

            lock (_lock)
            {
                if (leaveCount != _leaveCount || cancellationToken.IsCancellationRequested)
                    return GroupProblem.None;

                _session = session;
                _status = GroupStatus.Connecting;
                _problem = GroupProblem.None;
            }

            RaiseChanged();

            GroupProblem problem;
            using (cancellationToken.Register(session.Cancellation.Cancel))
            {
                session.Run = Task.Run(() => RunAsync(session));
                problem = await session.FirstResult.Task;
            }

            if (cancellationToken.IsCancellationRequested)
                await CloseSessionAsync();

            return problem;
        }
        finally
        {
            _gate.Release();
        }
    }

    // Only called while holding _gate. Says goodbye, releases the location and returns to Off.
    private async Task CloseSessionAsync()
    {
        Session? session;
        bool release, sayBye;
        lock (_lock)
        {
            session = _session;
            if (session is null)
                return;

            session.Left = true;
            release = session.Sharing;
            session.Sharing = false;
        }

        session.Cancellation.Cancel();
        await session.Run;

        lock (_lock)
            sayBye = session.Welcomed;

        if (sayBye)
            await SendAsync(GroupProtocol.Bye());
        await CloseRelayAsync();

        if (release)
            await ReleaseSharingAsync();

        lock (_lock)
        {
            _session = null;
            _status = GroupStatus.Off;
            _problem = GroupProblem.None;
        }

        RaiseChanged();
    }

    private async Task RunAsync(Session session)
    {
        var token = session.Cancellation.Token;
        try
        {
            if (session.Code is null)
            {
                var created = await _relay.CreateAsync(token);
                token.ThrowIfCancellationRequested();
                if (created.Code is null)
                {
                    await EndAsync(session, ProblemFor(created.Failure?.Error, false));
                    return;
                }

                lock (_lock)
                    session.Code = created.Code;
            }

            while (true)
            {
                await ConnectAndServeAsync(session, token);

                GroupProblem? end = null;
                var delay = TimeSpan.Zero;
                lock (_lock)
                {
                    // Keeps "Welcomed", so that CloseSessionAsync still says goodbye.
                    if (session.Left)
                        return;

                    session.Welcomed = false;
                    if (session.Fatal is { } fatal)
                        end = ProblemFor(fatal, session.EverWelcomed);
                    else if (!session.EverWelcomed)
                        end = ProblemFor(session.Lost?.Error, false);
                    else
                    {
                        _status = GroupStatus.Reconnecting;
                        delay = RetryDelay(session.Attempt++);
                    }
                }

                if (end is { } problem)
                {
                    await EndAsync(session, problem);
                    return;
                }

                await CloseRelayAsync();
                RaiseChanged();
                await Task.Delay(delay, _time, token);
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
            // Left: CloseSessionAsync cleans up.
        }
        catch (Exception)
        {
            // A group failure must never reach the dashboard or the trip recording.
            await EndAsync(session, GroupProblem.Rejected);
        }
        finally
        {
            session.FirstResult.TrySetResult(GroupProblem.None);
        }
    }

    // Returns when this connection is lost or the relay ended the group.
    private async Task ConnectAndServeAsync(Session session, CancellationToken token)
    {
        lock (_lock)
        {
            session.Lost = null;
            session.Welcomed = false;
        }

        var failure = await _relay.ConnectAsync(session.Code!, token);
        token.ThrowIfCancellationRequested();
        if (failure is not null)
        {
            lock (_lock)
            {
                session.Lost = failure;
                if (IsPermanent(failure.Error))
                    session.Fatal = failure.Error;
            }

            return;
        }

        using var welcomeTimeout = new CancellationTokenSource(WelcomeTimeout, _time);
        using var registration = welcomeTimeout.Token.Register(() =>
        {
            lock (_lock)
            {
                if (session.Welcomed)
                    return;

                session.Lost ??= new GroupRelayFailure();
                session.Signal();
            }
        });

        // A failed send is not acted on here: the reason (for example "err") may still be on its way in.
        await SendAsync(session.Hello);

        while (true)
        {
            await session.Wake.WaitAsync(token);

            var stop = false;
            LocationSample? sample = null;
            lock (_lock)
            {
                if (session.Fatal is not null || session.Lost is not null || session.Left)
                    return;
                if (!session.Welcomed)
                    continue;

                if (session.StopPending)
                    stop = true;
                else if (session.Sharing && session.Latest is { } latest && session.Policy.ShouldSend(latest))
                    sample = latest;
            }

            if (stop)
            {
                if (await SendAsync(GroupProtocol.Stop()))
                {
                    lock (_lock)
                        session.StopPending = false;
                }
            }
            else if (sample is not null && await SendAsync(GroupProtocol.Location(sample)))
            {
                lock (_lock)
                {
                    session.SentLocation = true;
                    session.Policy.MarkSent(sample);
                }
            }
        }
    }

    // The relay or the network ended the group for good.
    private async Task EndAsync(Session session, GroupProblem problem)
    {
        bool release;
        lock (_lock)
        {
            if (_session != session || session.Left)
                return;

            release = session.Sharing;
            session.Sharing = false;
            session.Welcomed = false;
            session.Ended = true;
            _status = GroupStatus.Ended;
            _problem = problem;
        }

        await CloseRelayAsync();
        if (release)
            await ReleaseSharingAsync();

        RaiseChanged();
        session.FirstResult.TrySetResult(problem);
    }

    private void OnSample(LocationSample sample)
    {
        lock (_lock)
        {
            if (_session is not { Sharing: true, Left: false } session)
                return;

            session.Latest = sample;
            session.Signal();
        }
    }

    private void OnMessage(string json)
    {
        if (GroupProtocol.Parse(json) is not { } message)
            return;

        var welcomed = false;
        Session? session;
        lock (_lock)
        {
            session = ActiveSession();
            if (session is null)
                return;

            switch (message)
            {
                case GroupEnded:
                    session.Fatal = GroupError.Expired;
                    session.Signal();
                    return;
                case GroupFailed failed:
                    if (IsPermanent(failed.Error))
                        session.Fatal = failed.Error;
                    else
                        session.Lost = new GroupRelayFailure(failed.Error);
                    session.Signal();
                    return;
                case GroupWelcome welcome:
                    welcomed = true;
                    session.Welcomed = session.EverWelcomed = true;
                    session.Attempt = 0;
                    session.ExpiresAt = welcome.ExpiresAt;
                    session.Policy.Reset();
                    // The relay may still hold the position of a "stop" that was lost with the old connection.
                    session.StopPending = !session.Sharing && session.SentLocation;
                    _status = GroupStatus.Connected;
                    session.Signal();
                    break;
            }

            session.Members.Apply(message);
        }

        RaiseChanged();
        if (welcomed)
            session.FirstResult.TrySetResult(GroupProblem.None);
    }

    private void OnDisconnected(GroupRelayFailure failure)
    {
        lock (_lock)
        {
            if (ActiveSession() is not { } session)
                return;

            session.Lost ??= failure;
            session.Welcomed = false;
            if (IsPermanent(failure.Error))
                session.Fatal = failure.Error;
            session.Signal();
        }
    }

    private Session? ActiveSession() => _session is { Left: false, Ended: false } session ? session : null;

    private async Task<bool> SendAsync(string message)
    {
        try
        {
            using var timeout = new CancellationTokenSource(SendTimeout);
            return await _relay.SendAsync(message, timeout.Token);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private async Task CloseRelayAsync()
    {
        try
        {
            await _relay.CloseAsync();
        }
        catch (Exception)
        {
            // Nothing to do with a connection that cannot even be closed.
        }
    }

    // Gives back both things that sharing holds: the location and the background service.
    private async Task ReleaseSharingAsync()
    {
        await ReleaseFeedAsync();

        try
        {
            await _keepAlive.StopAsync(CancellationToken.None);
        }
        catch (Exception)
        {
            // Must not break the caller; the coordinator has already dropped this reason.
        }
    }

    private async Task ReleaseFeedAsync()
    {
        try
        {
            await _feed.ReleaseAsync();
        }
        catch (Exception)
        {
            // Must not break the caller; the feed has already dropped this holder.
        }
    }

    private void RaiseChanged()
    {
        try
        {
            Changed?.Invoke();
        }
        catch (Exception)
        {
            // A faulty listener must not stop the connection loop.
        }
    }

    private TimeSpan RetryDelay(int attempt)
    {
        var seconds = Math.Min(MaxRetrySeconds, FirstRetrySeconds * Math.Pow(2, Math.Min(attempt, 10)));
        var jitter = 1 - RetryJitter + (2 * RetryJitter * _random());
        return TimeSpan.FromSeconds(Math.Min(MaxRetrySeconds, seconds * jitter));
    }

    private static bool IsPermanent(GroupError? error) => error is GroupError.Full or GroupError.NotFound
        or GroupError.Expired or GroupError.Disabled or GroupError.Version or GroupError.IdTaken;

    private static GroupProblem ProblemFor(GroupError? error, bool wasMember) => error switch
    {
        null => GroupProblem.NoInternet,
        GroupError.Full => GroupProblem.Full,
        // The relay forgets an expired group, so a member who comes back late is told "notfound".
        GroupError.NotFound => wasMember ? GroupProblem.Expired : GroupProblem.NotFound,
        GroupError.Expired => GroupProblem.Expired,
        GroupError.Disabled => GroupProblem.Unavailable,
        GroupError.Version => GroupProblem.UpdateRequired,
        _ => GroupProblem.Rejected
    };

    private sealed class Session(TimeProvider time)
    {
        public Guid Id { get; } = Guid.NewGuid();
        public Guid Key { get; } = Guid.NewGuid();
        public CancellationTokenSource Cancellation { get; } = new();
        public TaskCompletionSource<GroupProblem> FirstResult { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public SemaphoreSlim Wake { get; } = new(0, 1);
        public GroupMemberList Members { get; } = new(time);
        public GroupSendPolicy Policy { get; } = new(time);

        public Task Run { get; set; } = Task.CompletedTask;
        public string Hello { get; set; } = string.Empty;
        public string? Code { get; set; }
        public DateTimeOffset? ExpiresAt { get; set; }
        public LocationSample? Latest { get; set; }
        public bool Sharing { get; set; }
        public bool SentLocation { get; set; }
        public bool StopPending { get; set; }
        public bool Welcomed { get; set; }
        public bool EverWelcomed { get; set; }
        public bool Left { get; set; }
        public bool Ended { get; set; }
        public int Attempt { get; set; }
        public GroupRelayFailure? Lost { get; set; }
        public GroupError? Fatal { get; set; }

        /// <summary>Call under the service lock. Signals do not add up.</summary>
        public void Signal()
        {
            if (Wake.CurrentCount == 0)
                Wake.Release();
        }
    }
}
