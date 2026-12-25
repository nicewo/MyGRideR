namespace MYG.RideR.Application.Navigation;

public readonly record struct GeoPoint(double Latitude, double Longitude);

/// <param name="Name">Short title for the list.</param>
/// <param name="Address">Full address as returned by the server.</param>
public sealed record PlaceResult(string Name, string Address, GeoPoint Location);

/// <param name="Location">Where the manoeuvre happens.</param>
/// <param name="Type">OSRM manoeuvre type ("turn", "roundabout", "arrive", ...).</param>
/// <param name="Modifier">OSRM direction ("left", "slight right", "uturn", ...).</param>
/// <param name="Street">Name of the road taken after the manoeuvre; may be empty.</param>
/// <param name="StepMeters">Road distance from this manoeuvre to the next one.</param>
public sealed record RouteManeuver(
    GeoPoint Location, string Type, string? Modifier, string Street, double StepMeters, int? Exit = null);

public sealed record NavigationRoute(IReadOnlyList<GeoPoint> Points, double DistanceMeters, double DurationSeconds)
{
    /// <summary>All OSRM steps in riding order, starting with "depart"; empty when the server sent none.</summary>
    public IReadOnlyList<RouteManeuver> Maneuvers { get; init; } = [];
}

/// <summary>The route shown on the dashboard map.</summary>
public sealed record ActiveRoute(string Destination, NavigationRoute Route, bool FromApproximateOrigin)
{
    /// <summary>The place that was picked; a new route is calculated to it after leaving this one.</summary>
    public GeoPoint? Target { get; init; }

    /// <summary>Replaced a route while riding; the map does not zoom out to it.</summary>
    public bool IsReroute { get; init; }
}

public enum NavigationError
{
    Unreachable,
    Timeout,
    ServerBusy,
    ServerError,
    InvalidResponse,
    NoRoute
}

public sealed class NavigationException : Exception
{
    public NavigationException(NavigationError error, Exception? inner = null)
        : base(MessageFor(error), inner) => Error = error;

    public NavigationError Error { get; }

    private static string MessageFor(NavigationError error) => error switch
    {
        NavigationError.Unreachable => "Sunucuya ulaşılamadı. İnternet bağlantısını denetleyin.",
        NavigationError.Timeout => "Sunucu yanıt vermedi. Tekrar deneyin.",
        NavigationError.ServerBusy => "Sunucu meşgul. Biraz sonra tekrar deneyin.",
        NavigationError.NoRoute => "Bu hedefe rota bulunamadı.",
        NavigationError.InvalidResponse => "Sunucudan anlaşılmayan bir yanıt geldi.",
        _ => "Sunucu hata verdi. Sunucu adresini denetleyin."
    };
}
