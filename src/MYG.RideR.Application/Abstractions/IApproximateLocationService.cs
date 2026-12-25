namespace MYG.RideR.Application.Abstractions;

/// <summary>
/// A network/fused position, only for showing on the map until GPS has a fix. Deliberately not a
/// <see cref="MYG.RideR.Core.Domain.LocationSample"/>, so it cannot reach recording, distance, speed or GPX.
/// </summary>
/// <param name="Age">How old the position was when it was delivered.</param>
public sealed record ApproximateLocation(double Latitude, double Longitude, double AccuracyMeters, TimeSpan Age);

public interface IApproximateLocationService
{
    event Action<ApproximateLocation>? ApproximateLocationChanged;

    /// <summary>Main thread only. Raises the last known position (if any), then updates. False when unavailable.</summary>
    bool Start();

    /// <summary>Main thread only.</summary>
    void Stop();
}
