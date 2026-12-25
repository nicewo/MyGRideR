using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Location;
using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Location;

public sealed class ApproximatePositionCoordinatorTests
{
    private static readonly ApproximateLocation Coarse = new(41.0, 29.0, 500, TimeSpan.Zero);

    private readonly ManualTime _time = new();
    private readonly FakeApproximateService _service = new();

    private ApproximatePositionCoordinator CreateActive()
    {
        var coordinator = new ApproximatePositionCoordinator(_service, _time);
        coordinator.SetActive(true);
        return coordinator;
    }

    [Fact]
    public void WithoutGps_ShowsTheApproximatePosition()
    {
        var coordinator = CreateActive();

        _service.Raise(Coarse);

        Assert.True(_service.Running);
        Assert.Same(Coarse, coordinator.Current);
    }

    [Fact]
    public void LastKnownRaisedDuringStart_IsShownOnlyWhenRecentEnough()
    {
        _service.LastKnown = Coarse with { Age = TimeSpan.FromMinutes(10) };
        Assert.NotNull(CreateActive().Current);

        _service.LastKnown = Coarse with { Age = TimeSpan.FromMinutes(11) };
        Assert.Null(CreateActive().Current);
    }

    [Fact]
    public void GpsFix_TakesOver_AndStopsListening()
    {
        var coordinator = CreateActive();
        _service.Raise(Coarse);
        var changes = new List<ApproximateLocation?>();
        coordinator.Changed += changes.Add;

        coordinator.ReportGpsFix();
        _service.Raise(Coarse);

        Assert.False(_service.Running);
        Assert.Null(coordinator.Current);
        Assert.Null(Assert.Single(changes));
    }

    [Fact]
    public void GpsSilentForMoreThanThirtySeconds_ListensAgain()
    {
        var coordinator = CreateActive();
        coordinator.ReportGpsFix();

        _time.Advance(30);
        coordinator.Update();
        Assert.False(_service.Running);

        _time.Advance(1);
        coordinator.Update();
        _service.Raise(Coarse);

        Assert.True(_service.Running);
        Assert.Same(Coarse, coordinator.Current);
    }

    [Fact]
    public void Deactivated_StopsListening_AndStaysStopped()
    {
        var coordinator = CreateActive();
        _service.Raise(Coarse);

        coordinator.SetActive(false);
        coordinator.Update();

        Assert.False(_service.Running);
        Assert.Null(coordinator.Current);
    }

    [Fact]
    public void FailedStart_IsRetried()
    {
        _service.StartResult = false;
        var coordinator = CreateActive();
        Assert.False(_service.Running);

        _service.StartResult = true;
        coordinator.Update();

        Assert.True(_service.Running);
    }

    [Fact]
    public async Task ApproximatePosition_NeverReachesTheFeedOrTheRecording()
    {
        var feed = new LiveLocationFeed(new SilentGpsService());
        var received = 0;
        feed.SampleReceived += _ => received++;
        await feed.AcquireAsync();
        var recorder = new TripRecorder(feed, new NullRepository(), TimeProvider.System, new NoKeepAlive());
        await recorder.StartAsync();
        CreateActive();

        _service.Raise(Coarse);
        _service.Raise(Coarse with { Latitude = 41.1 });

        Assert.Equal(0, received);
        Assert.Null(feed.LatestSample);
        Assert.Empty(recorder.GetCurrentRoutePoints());
        Assert.Equal(0, recorder.GetCurrentSummary(DateTimeOffset.UtcNow)!.DistanceKm);
    }

    private sealed class FakeApproximateService : IApproximateLocationService
    {
        public bool StartResult { get; set; } = true;
        public bool Running { get; private set; }
        public ApproximateLocation? LastKnown { get; set; }
        public event Action<ApproximateLocation>? ApproximateLocationChanged;

        public bool Start()
        {
            Running = StartResult;
            if (Running && LastKnown is not null)
                Raise(LastKnown);
            return StartResult;
        }

        public void Stop() => Running = false;

        public void Raise(ApproximateLocation location) => ApproximateLocationChanged?.Invoke(location);
    }

    private sealed class NoKeepAlive : IRecordingKeepAlive
    {
        public Task StartAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task StopAsync(CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class SilentGpsService : ILocationService
    {
        public event Action<LocationSample>? LocationChanged
        {
            add { }
            remove { }
        }

        public Task<bool> StartAsync(CancellationToken cancellationToken = default) => Task.FromResult(true);

        public Task StopAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class NullRepository : ITripRepository
    {
        public Task SaveAsync(Trip trip, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CreateAsync(Guid id, DateTimeOffset startedAt, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task AppendSamplesAsync(Guid tripId, int firstSeq, IReadOnlyList<LocationSample> samples, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task CompleteAsync(Guid tripId, DateTimeOffset endedAt, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task<IReadOnlyList<Trip>> ListUnfinishedAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Trip>>([]);

        public Task<Trip?> GetAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<Trip?>(null);

        public Task<IReadOnlyList<Trip>> ListAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<Trip>>([]);

        public Task<IReadOnlyList<TripHeader>> ListHeadersAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<TripHeader>>([]);

        public Task<string?> GetNameAsync(Guid id, CancellationToken cancellationToken = default) => Task.FromResult<string?>(null);

        public Task RenameAsync(Guid id, string? name, CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }

    private sealed class ManualTime : TimeProvider
    {
        private long _ticks;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => _ticks;

        public void Advance(int seconds) => _ticks += seconds * TimeSpan.TicksPerSecond;
    }
}
