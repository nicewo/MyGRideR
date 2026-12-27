namespace MYG.RideR.Core.Domain;

public static class TrackingThresholds
{
    public const double MaxAccuracyMeters = 25;
    public const double MinSegmentMeters = 5;
    public const double MaxPlausibleSpeedMps = 83.3;
    public const int JumpReanchorCount = 3;

    /// <summary>Below this GPS speed (3 km/h) the bike is standing still.</summary>
    public const double StopSpeedMps = 3 / 3.6;

    /// <summary>Standing still this long counts as parked (coffee break, phone indoors).</summary>
    public const double ParkedAfterSeconds = 60;

    /// <summary>
    /// A parked bike has left only this far from the spot. Indoors the GPS wandered up to 150 m on a real ride.
    /// </summary>
    public const double ParkedRadiusMeters = 200;

    /// <summary>Consecutive accurate samples outside the radius before the bike counts as gone.</summary>
    public const int DepartureSampleCount = 5;
}
