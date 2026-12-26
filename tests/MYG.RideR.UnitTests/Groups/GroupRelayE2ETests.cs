using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Groups;
using MYG.RideR.Application.Location;
using MYG.RideR.Core.Domain;
using MYG.RideR.Infrastructure.Groups;

namespace MYG.RideR.UnitTests.Groups;

/// <summary>Skipped unless the named environment variable points to a running local relay.</summary>
public sealed class RelayFactAttribute : FactAttribute
{
    public RelayFactAttribute(string variable = "RIDER_RELAY_URL")
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(variable)))
            Skip = $"{variable} yok; server/relay içinde 'npm run e2e:dotnet' ile çalışır.";
    }
}

/// <summary>Real relay client, service and location feed against `wrangler dev`.</summary>
[Trait("Category", "RelayE2E")]
public sealed class GroupRelayE2ETests : IAsyncLifetime
{
    // Longer than the 5 s send interval, so that a location that should not go out had its chance.
    private static readonly TimeSpan SilenceWait = TimeSpan.FromSeconds(6);

    private readonly List<Phone> _phones = [];

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync()
    {
        foreach (var phone in _phones)
            await phone.DisposeAsync();
    }

    [RelayFact]
    public async Task CreateAndJoin_LocationsGoBothWays_ThenStopSharing()
    {
        var (ali, veli) = await Pair();

        ali.Move(39.11111);
        veli.Move(39.22222);
        await Until(() => veli.Sees(39.11111) && ali.Sees(39.22222));

        await ali.Service.StopSharingAsync();
        await Until(() => veli.Service.Current.Members is [{ IsSharing: false, LastLocation: null }]);
        Assert.False(ali.Gps.Running);

        await Task.Delay(SilenceWait);
        ali.Move(39.33333);
        await Task.Delay(TimeSpan.FromSeconds(1));
        Assert.Null(Assert.Single(veli.Service.Current.Members).LastLocation);
    }

    [RelayFact]
    public async Task AfterLeaving_NoLocationGoesOut()
    {
        var (ali, veli) = await Pair();
        ali.Move(39.11111);
        await Until(() => veli.Sees(39.11111));

        await ali.Service.LeaveAsync();
        await Until(() => veli.Service.Current.Members.Count == 0);
        var received = veli.Received.Count;
        Assert.False(ali.Gps.Running);

        await Task.Delay(SilenceWait);
        ali.Move(39.33333);
        await Task.Delay(TimeSpan.FromSeconds(1));

        Assert.Equal(received, veli.Received.Count);
        Assert.Equal(GroupStatus.Off, ali.Service.Current.Status);
    }

    [RelayFact("RIDER_RELAY_CONTROL_URL")]
    public async Task RelayRestart_BothReconnectAndKeepSharing()
    {
        var (ali, veli) = await Pair();
        ali.Move(39.11111);
        veli.Move(39.22222);
        await Until(() => veli.Sees(39.11111) && ali.Sees(39.22222));

        var reconnecting = 0;
        ali.Service.Changed += () =>
        {
            if (ali.Service.Current.Status == GroupStatus.Reconnecting)
                Interlocked.Exchange(ref reconnecting, 1);
        };

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(90) };
        var control = Environment.GetEnvironmentVariable("RIDER_RELAY_CONTROL_URL");
        using var response = await http.PostAsync($"{control}/restart", null);
        response.EnsureSuccessStatusCode();

        await Until(() => Volatile.Read(ref reconnecting) == 1 && Together(ali) && Together(veli), 90);

        // The relay forwards one location per 2 s and the phone sends one per 5 s.
        await Task.Delay(SilenceWait);
        ali.Move(39.44444);
        veli.Move(39.55555);
        await Until(() => veli.Sees(39.44444) && ali.Sees(39.55555));

        static bool Together(Phone phone) =>
            phone.Service.Current is { Status: GroupStatus.Connected, IsSharing: true, Members: [{ IsConnected: true }] };
    }

    [RelayFact]
    public async Task NinthRider_IsToldTheGroupIsFull()
    {
        var first = NewPhone();
        Assert.Equal(GroupProblem.None, await first.Service.CreateAsync("Sürücü 1", 0));
        var code = first.Service.Current.Code!;
        for (var i = 2; i <= GroupLimits.MaxMembers; i++)
            Assert.Equal(GroupProblem.None, await NewPhone().Service.JoinAsync(code, $"Sürücü {i}", i % 8));

        var ninth = NewPhone();

        Assert.Equal(GroupProblem.Full, await ninth.Service.JoinAsync(code, "Sürücü 9", 1));
        Assert.Equal(GroupStatus.Ended, ninth.Service.Current.Status);
        await Until(() => first.Service.Current.Members.Count == GroupLimits.MaxMembers - 1);
    }

    [RelayFact]
    public async Task WrongCode_IsNotFound()
    {
        var phone = NewPhone();

        Assert.Equal(GroupProblem.NotFound, await phone.Service.JoinAsync("2222-2222", "Ali", 1));
        Assert.Equal(GroupStatus.Ended, phone.Service.Current.Status);
    }

    [RelayFact("RIDER_RELAY_DISABLED_URL")]
    public async Task DisabledRelay_IsUnavailableForCreateAndJoin()
    {
        var phone = NewPhone("RIDER_RELAY_DISABLED_URL");

        Assert.Equal(GroupProblem.Unavailable, await phone.Service.CreateAsync("Ali", 1));
        Assert.Equal(GroupProblem.Unavailable, await phone.Service.JoinAsync("2222-2222", "Ali", 1));
        Assert.False(phone.Gps.Running);
    }

    private Phone NewPhone(string variable = "RIDER_RELAY_URL")
    {
        var phone = new Phone(Environment.GetEnvironmentVariable(variable)!);
        _phones.Add(phone);
        return phone;
    }

    // Two riders in one group, both sharing.
    private async Task<(Phone, Phone)> Pair()
    {
        var ali = NewPhone();
        var veli = NewPhone();
        Assert.Equal(GroupProblem.None, await ali.Service.CreateAsync("Ali", 1));
        Assert.Equal(GroupProblem.None, await veli.Service.JoinAsync(ali.Service.Current.Code!, "Veli", 2));
        Assert.Equal(GroupProblem.None, await ali.Service.StartSharingAsync());
        Assert.Equal(GroupProblem.None, await veli.Service.StartSharingAsync());
        await Until(() => ali.Service.Current.Members.Count == 1);
        return (ali, veli);
    }

    private static async Task Until(Func<bool> condition, int seconds = 20)
    {
        var deadline = DateTime.UtcNow.AddSeconds(seconds);
        while (!condition())
        {
            Assert.True(DateTime.UtcNow < deadline, "timed out");
            await Task.Delay(20);
        }
    }

    private sealed class Phone : IAsyncDisposable
    {
        private readonly WebSocketGroupRelayClient _relay;
        private readonly List<string> _received = [];

        public Phone(string address)
        {
            var options = new GroupRelayOptions { Address = address };
            _relay = new WebSocketGroupRelayClient(options);
            _relay.MessageReceived += json =>
            {
                lock (_received)
                    _received.Add(json);
            };
            Service = new GroupRideService(
                new LiveLocationFeed(Gps), _relay, options, TimeProvider.System, new NoKeepAlive());
        }

        public FakeGps Gps { get; } = new();

        public GroupRideService Service { get; }

        public List<string> Received
        {
            get
            {
                lock (_received)
                    return [.. _received];
            }
        }

        // 20 m/s: the fastest send interval.
        public void Move(double latitude) => Gps.Emit(new LocationSample(latitude, 30, DateTimeOffset.UtcNow, 20));

        public bool Sees(double latitude) =>
            Service.Current.Members.Any(m => m.LastLocation?.Latitude == latitude);

        public async ValueTask DisposeAsync()
        {
            await Service.LeaveAsync();
            _relay.Dispose();
        }
    }

    private sealed class FakeGps : ILocationService
    {
        public event Action<LocationSample>? LocationChanged;

        public bool Running { get; private set; }

        public void Emit(LocationSample sample) => LocationChanged?.Invoke(sample);

        public Task<bool> StartAsync(CancellationToken cancellationToken = default)
        {
            Running = true;
            return Task.FromResult(true);
        }

        public Task StopAsync(CancellationToken cancellationToken = default)
        {
            Running = false;
            return Task.CompletedTask;
        }
    }

    private sealed class NoKeepAlive : IGroupKeepAlive
    {
        public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
    }
}
