using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Groups;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Groups;

public class GroupRideServiceTests
{
    private const string Code = "K7M4P2QX";
    private static readonly Guid Other = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private readonly FakeFeed _feed = new();
    private readonly FakeRelay _relay = new();
    private readonly ManualTimeProvider _time = new();
    private readonly FakeKeepAlive _keepAlive = new();
    private readonly GroupRideService _service;

    public GroupRideServiceTests()
    {
        _service = new GroupRideService(
            _feed, _relay, new GroupRelayOptions { Address = "https://relay.example" }, _time, _keepAlive, () => 0.5);
    }

    [Fact]
    public async Task KeepAlive_FollowsSharing_AndNotReconnecting()
    {
        await Join();
        Assert.Equal(0, _keepAlive.Started);

        await _service.StartSharingAsync();
        _relay.Drop();
        await Until(() => _time.HasTimer(2));
        _time.Advance(2);
        await Until(() => _service.Current.Status == GroupStatus.Connected);
        Assert.Equal((1, 0), (_keepAlive.Started, _keepAlive.Stopped));

        await _service.StopSharingAsync();
        await _service.StopSharingAsync();
        Assert.Equal((1, 1), (_keepAlive.Started, _keepAlive.Stopped));

        await _service.StartSharingAsync();
        await _service.LeaveAsync();
        Assert.Equal((2, 2), (_keepAlive.Started, _keepAlive.Stopped));
    }

    [Fact]
    public async Task KeepAlive_StopsWhenTheGroupEnds()
    {
        await Join();
        await _service.StartSharingAsync();

        _relay.Receive("""{"t":"end"}""");

        await Until(() => _keepAlive.Stopped == 1);
        await _service.LeaveAsync();
        Assert.Equal(1, _keepAlive.Stopped);
    }

    [Fact]
    public async Task Sharing_IsRefusedWhenTheBackgroundServiceCannotStart()
    {
        await Join();
        _keepAlive.Fail = true;

        Assert.Equal(GroupProblem.BackgroundUnavailable, await _service.StartSharingAsync());

        Assert.False(_service.Current.IsSharing);
        Assert.Equal((1, 1), (_feed.Acquired, _feed.Released));
        _feed.Emit(Sample(39));
        await Settle();
        Assert.Empty(_relay.Of("loc"));
    }

    private static string Welcome(string members = "") => $$"""{"t":"welcome","exp":1900000000,"m":[{{members}}]}""";

    private static async Task Until(Func<bool> condition)
    {
        var deadline = DateTime.UtcNow.AddSeconds(5);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "timed out");
            await Task.Delay(2);
        }
    }

    // Lets the background loop finish whatever it was woken for, before asserting that nothing happened.
    private static Task Settle() => Task.Delay(50);

    private async Task Join()
    {
        Assert.Equal(GroupProblem.None, await _service.JoinAsync("k7m4-p2qx", "Ali", 1));
        Assert.Equal(GroupStatus.Connected, _service.Current.Status);
    }

    private LocationSample Sample(double latitude) => new(latitude, 30, _time.GetUtcNow(), 20);

    [Fact]
    public async Task Create_JoinsTheNewGroupWithoutSharing()
    {
        Assert.Equal(GroupProblem.None, await _service.CreateAsync("Ali", 1));

        Assert.Equal(Code, _service.Current.Code);
        Assert.False(_service.Current.IsSharing);
        Assert.Equal(0, _feed.Acquired);
        _feed.Emit(Sample(39));
        await Settle();
        Assert.Empty(_relay.Of("loc"));
    }

    [Fact]
    public async Task Sharing_AcquiresAndReleasesExactlyOnce()
    {
        await Join();

        await _service.StartSharingAsync();
        await _service.StartSharingAsync();
        await _service.StopSharingAsync();
        await _service.StopSharingAsync();
        await _service.StartSharingAsync();
        await Task.WhenAll(_service.LeaveAsync(), _service.LeaveAsync());
        await _service.StopSharingAsync();

        Assert.Equal(2, _feed.Acquired);
        Assert.Equal(2, _feed.Released);
        Assert.Equal(GroupStatus.Off, _service.Current.Status);
        Assert.Single(_relay.Of("bye"));
    }

    [Fact]
    public async Task Sharing_IsRefusedWhenTheLocationCannotStart()
    {
        await Join();
        _feed.CanStart = false;

        Assert.Equal(GroupProblem.LocationUnavailable, await _service.StartSharingAsync());

        Assert.False(_service.Current.IsSharing);
        await _service.LeaveAsync();
        Assert.Equal(0, _feed.Released);
    }

    [Fact]
    public async Task Leave_SendsNoLocationAfterwards()
    {
        await Join();
        await _service.StartSharingAsync();
        _feed.Emit(Sample(39));
        await Until(() => _relay.Of("loc").Count == 1);

        await _service.LeaveAsync();
        var sent = _relay.Sent.Count;
        _time.Advance(60);
        _feed.Emit(Sample(40));
        await Settle();

        Assert.Equal(sent, _relay.Sent.Count);
        Assert.Contains("\"bye\"", _relay.Sent[^1]);
    }

    [Fact]
    public async Task Leave_WhileConnectingGivesUp()
    {
        _relay.Hang = true;
        var join = _service.JoinAsync(Code, "Ali", 1);
        await Until(() => _relay.Connects == 1);

        await _service.LeaveAsync();
        await join;

        Assert.Equal(GroupStatus.Off, _service.Current.Status);
        Assert.Empty(_relay.Sent);
    }

    [Fact]
    public async Task Location_FollowsTheSendInterval()
    {
        await Join();
        await _service.StartSharingAsync();
        _feed.Emit(Sample(39.1));
        await Until(() => _relay.Of("loc").Count == 1);

        _time.Advance(4);
        _feed.Emit(Sample(39.2));
        await Settle();
        Assert.Single(_relay.Of("loc"));

        _time.Advance(1);
        _feed.Emit(Sample(39.3));
        await Until(() => _relay.Of("loc").Count == 2);
        Assert.Contains("39.3", _relay.Of("loc")[1]);
    }

    [Fact]
    public async Task SlowNetwork_SendsOnlyTheNewestPosition()
    {
        await Join();
        await _service.StartSharingAsync();
        var block = new TaskCompletionSource();
        _relay.Block = block.Task;
        _feed.Emit(Sample(39.1));
        await Until(() => _relay.Blocked == 1);

        _time.Advance(10);
        _feed.Emit(Sample(39.2));
        _feed.Emit(Sample(39.3));
        _feed.Emit(Sample(39.4));
        _time.Advance(10);
        _relay.Block = null;
        block.SetResult();
        await Until(() => _relay.Of("loc").Count == 1);

        // The interval counts from the end of the slow send; the waiting sample is the newest one.
        _time.Advance(5);
        _feed.Emit(Sample(39.5));
        await Until(() => _relay.Of("loc").Count == 2);
        await Settle();
        Assert.Equal(2, _relay.Of("loc").Count);
        Assert.Contains("39.5", _relay.Of("loc")[1]);
    }

    [Fact]
    public async Task LostConnection_ReconnectsWithBackoffAndSameIdentity_KeepingMembers()
    {
        _relay.WelcomeMessage = Welcome($$"""{"id":"{{Other}}","n":"Veli","c":2}""");
        await Join();
        var hello = _relay.Of("hello")[0];

        _relay.Failure = new GroupRelayFailure();
        _relay.Drop();
        await Until(() => _time.HasTimer(2));
        Assert.Equal(GroupStatus.Reconnecting, _service.Current.Status);
        Assert.Single(_service.Current.Members);

        _time.Advance(2);
        await Until(() => _time.HasTimer(4));
        _relay.Failure = null;
        _time.Advance(4);

        await Until(() => _service.Current.Status == GroupStatus.Connected);
        Assert.Equal(3, _relay.Connects);
        Assert.Equal(hello, _relay.Of("hello")[1]);
    }

    [Fact]
    public async Task Reconnect_AfterAStopSaysStopAgain()
    {
        await Join();
        await _service.StartSharingAsync();
        _feed.Emit(Sample(39));
        await Until(() => _relay.Of("loc").Count == 1);
        await _service.StopSharingAsync();
        await Until(() => _relay.Of("stop").Count == 1);

        _relay.Drop();
        await Until(() => _time.HasTimer(2));
        _time.Advance(2);

        await Until(() => _relay.Of("stop").Count == 2);
    }

    [Theory]
    [InlineData("full", GroupProblem.Full)]
    [InlineData("notfound", GroupProblem.NotFound)]
    [InlineData("expired", GroupProblem.Expired)]
    [InlineData("disabled", GroupProblem.Unavailable)]
    [InlineData("version", GroupProblem.UpdateRequired)]
    [InlineData("idtaken", GroupProblem.Rejected)]
    public async Task PermanentError_EndsWithoutRetry(string error, GroupProblem expected)
    {
        _relay.WelcomeMessage = $$"""{"t":"err","e":"{{error}}"}""";

        Assert.Equal(expected, await _service.JoinAsync(Code, "Ali", 1));

        Assert.Equal(GroupStatus.Ended, _service.Current.Status);
        Assert.Equal(expected, _service.Current.Problem);
        _time.Advance(120);
        await Settle();
        Assert.Equal(1, _relay.Connects);
    }

    [Fact]
    public async Task GroupEnd_ReleasesTheLocationOnce()
    {
        await Join();
        await _service.StartSharingAsync();

        _relay.Receive("""{"t":"end"}""");

        await Until(() => _feed.Released == 1);
        Assert.Equal(GroupStatus.Ended, _service.Current.Status);
        Assert.Equal(GroupProblem.Expired, _service.Current.Problem);
        await _service.LeaveAsync();
        Assert.Equal(1, _feed.Released);
        Assert.Equal(GroupStatus.Off, _service.Current.Status);
    }

    [Fact]
    public async Task NoInternet_EndsTheFirstAttempt()
    {
        _relay.Failure = new GroupRelayFailure();

        Assert.Equal(GroupProblem.NoInternet, await _service.JoinAsync(Code, "Ali", 1));
        Assert.Equal(GroupStatus.Ended, _service.Current.Status);
    }

    [Fact]
    public async Task QuotaOnCreate_IsReported()
    {
        _relay.CreateResult = new GroupCreateResult(null, new GroupRelayFailure(GroupError.Disabled));

        Assert.Equal(GroupProblem.Unavailable, await _service.CreateAsync("Ali", 1));
        Assert.Equal(0, _relay.Connects);
    }

    [Fact]
    public async Task Failures_DoNotEscape()
    {
        _service.Changed += () => throw new InvalidOperationException();
        await Join();
        _relay.Throw = true;

        await _service.StartSharingAsync();
        _feed.Emit(Sample(39));
        await Settle();
        await _service.LeaveAsync();

        Assert.Equal(1, _feed.Released);
    }

    [Theory]
    [InlineData("", false)]
    [InlineData("http://example.com", false)]
    [InlineData("ftp://example.com", false)]
    [InlineData("https://example.com", true)]
    [InlineData("http://localhost:8787", true)]
    [InlineData("http://127.0.0.1:8787", true)]
    public void Options_AcceptOnlySafeAddresses(string address, bool enabled) =>
        Assert.Equal(enabled, new GroupRelayOptions { Address = address }.IsEnabled);

    private sealed class FakeKeepAlive : IGroupKeepAlive
    {
        public bool Fail { get; set; }
        public int Started { get; private set; }
        public int Stopped { get; private set; }

        public Task StartAsync(CancellationToken ct = default)
        {
            if (Fail)
                throw new InvalidOperationException();
            Started++;
            return Task.CompletedTask;
        }

        public Task StopAsync(CancellationToken ct = default)
        {
            Stopped++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeFeed : ILiveLocationFeed
    {
        public bool CanStart { get; set; } = true;
        public int Acquired { get; private set; }
        public int Released { get; private set; }
        public LocationSample? LatestSample { get; private set; }
        public event Action<LocationSample>? SampleReceived;

        public void Emit(LocationSample sample)
        {
            LatestSample = sample;
            SampleReceived?.Invoke(sample);
        }

        public Task<bool> AcquireAsync(CancellationToken cancellationToken = default)
        {
            if (CanStart)
                Acquired++;
            return Task.FromResult(CanStart);
        }

        public Task ReleaseAsync(CancellationToken cancellationToken = default)
        {
            Released++;
            return Task.CompletedTask;
        }
    }

    private sealed class FakeRelay : IGroupRelayClient
    {
        private readonly List<string> _sent = [];

        public event Action<string>? MessageReceived;
        public event Action<GroupRelayFailure>? Disconnected;

        public GroupCreateResult CreateResult { get; set; } = new(Code);
        public GroupRelayFailure? Failure { get; set; }
        public string WelcomeMessage { get; set; } = Welcome();
        public bool Hang { get; set; }
        public bool Throw { get; set; }
        public Task? Block { get; set; }
        public int Blocked { get; private set; }
        public int Connects { get; private set; }

        public List<string> Sent
        {
            get
            {
                lock (_sent)
                    return [.. _sent];
            }
        }

        public List<string> Of(string type) => Sent.Where(m => m.Contains($"\"t\":\"{type}\"")).ToList();

        public void Receive(string json) => MessageReceived?.Invoke(json);

        public void Drop() => Disconnected?.Invoke(new GroupRelayFailure());

        public Task<GroupCreateResult> CreateAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(CreateResult);

        public async Task<GroupRelayFailure?> ConnectAsync(string code, CancellationToken cancellationToken = default)
        {
            Connects++;
            if (Hang)
                await Task.Delay(Timeout.Infinite, cancellationToken);
            return Failure;
        }

        public async Task<bool> SendAsync(string message, CancellationToken cancellationToken = default)
        {
            if (Throw)
                throw new IOException();
            if (Block is { } block)
            {
                Blocked++;
                await block;
            }

            lock (_sent)
                _sent.Add(message);
            if (message.Contains("\"hello\""))
                Receive(WelcomeMessage);
            return true;
        }

        public Task CloseAsync() => Task.CompletedTask;
    }
}
