using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Application.Trips;

/// <summary>Deletes saved trips, refusing the one the recorder is still working on.</summary>
public sealed class TripDeleter(ITripRepository repository, ITripRecorder recorder)
{
    public const string ActiveTripMessage = "Önce kaydı durdur.";

    public bool IsActive(Guid id) => recorder.CurrentTrip?.Id == id;

    /// <returns>False when the trip is the active one; nothing is deleted then.</returns>
    public async Task<bool> TryDeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        if (IsActive(id))
            return false;

        await repository.DeleteAsync(id, cancellationToken);
        return true;
    }
}
