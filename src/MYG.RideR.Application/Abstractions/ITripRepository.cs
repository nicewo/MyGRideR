using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Abstractions;

public interface ITripRepository
{
    Task SaveAsync(Trip trip, CancellationToken cancellationToken = default);

    Task<Trip?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Trip>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Header + summary columns only (no samples), StartedAt DESC. Backfills NULL summary columns of finished trips.</summary>
    Task<IReadOnlyList<TripHeader>> ListHeadersAsync(CancellationToken cancellationToken = default);

    /// <summary>Writes the trip header row (EndedAt NULL) when a trip starts.</summary>
    Task CreateAsync(Guid id, DateTimeOffset startedAt, CancellationToken cancellationToken = default);

    /// <summary>Appends samples in one transaction; <paramref name="firstSeq"/> is the Seq of the first sample.</summary>
    Task AppendSamplesAsync(Guid tripId, int firstSeq, IReadOnlyList<LocationSample> samples, CancellationToken cancellationToken = default);

    Task CompleteAsync(Guid tripId, DateTimeOffset endedAt, CancellationToken cancellationToken = default);

    /// <summary>User-given name; null when the trip has none or does not exist.</summary>
    Task<string?> GetNameAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Stores the name trimmed and capped at <see cref="TripNaming.MaxLength"/>; empty clears it.</summary>
    Task RenameAsync(Guid id, string? name, CancellationToken cancellationToken = default);

    /// <summary>Deletes the trip and its samples in one transaction.</summary>
    Task DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Trips with EndedAt IS NULL.</summary>
    Task<IReadOnlyList<Trip>> ListUnfinishedAsync(CancellationToken cancellationToken = default);
}
