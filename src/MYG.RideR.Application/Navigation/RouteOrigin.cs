using MYG.RideR.Application.Abstractions;
using MYG.RideR.Core.Domain;

namespace MYG.RideR.Application.Navigation;

public sealed record RouteOrigin(GeoPoint Location, bool IsApproximate)
{
    /// <summary>The GPS position if there is a fix, else the approximate one, else null.</summary>
    public static RouteOrigin? Select(LocationSample? gpsFix, ApproximateLocation? approximate)
    {
        if (gpsFix is not null)
            return new RouteOrigin(new GeoPoint(gpsFix.Latitude, gpsFix.Longitude), false);

        return approximate is null
            ? null
            : new RouteOrigin(new GeoPoint(approximate.Latitude, approximate.Longitude), true);
    }
}
