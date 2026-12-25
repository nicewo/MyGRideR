using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.UnitTests.Trips;

public sealed class TripDeleterTests
{
    private sealed class Recorder : ITripRecorder
    {
        public Trip? CurrentTrip { get; init; }
        public TripSummary? GetCurrentSummary(DateTimeOffset now) => null;
        public IReadOnlyList<(double Lat, double Lon)> GetCurrentRoutePoints() => [];
        public Task<Trip> StartAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Trip> StopAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<int> RecoverUnfinishedAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
    }

    private sealed class Repository : ITripRepository
    {
        public List<Guid> Deleted { get; } = [];

        public Task DeleteAsync(Guid id, CancellationToken cancellationToken = default)
        {
            Deleted.Add(id);
            return Task.CompletedTask;
        }

        public Task SaveAsync(Trip trip, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<Trip?> GetAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Trip>> ListAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<TripHeader>> ListHeadersAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CreateAsync(Guid id, DateTimeOffset startedAt, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task AppendSamplesAsync(Guid tripId, int firstSeq, IReadOnlyList<LocationSample> samples, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task CompleteAsync(Guid tripId, DateTimeOffset endedAt, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<IReadOnlyList<Trip>> ListUnfinishedAsync(CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task<string?> GetNameAsync(Guid id, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task RenameAsync(Guid id, string? name, CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task ActiveTrip_IsNotDeleted()
    {
        var active = Trip.Start(new DateTimeOffset(2026, 1, 1, 10, 0, 0, TimeSpan.Zero));
        var repository = new Repository();
        var deleter = new TripDeleter(repository, new Recorder { CurrentTrip = active });

        Assert.False(await deleter.TryDeleteAsync(active.Id));
        Assert.Empty(repository.Deleted);
    }

    [Fact]
    public async Task OtherTrip_IsDeleted()
    {
        var repository = new Repository();
        var deleter = new TripDeleter(repository, new Recorder());
        var id = Guid.NewGuid();

        Assert.True(await deleter.TryDeleteAsync(id));
        Assert.Equal(id, Assert.Single(repository.Deleted));
    }
}
