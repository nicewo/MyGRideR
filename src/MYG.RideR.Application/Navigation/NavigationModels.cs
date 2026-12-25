namespace MYG.RideR.Application.Navigation;

public readonly record struct GeoPoint(double Latitude, double Longitude);

/// <param name="Name">Short title for the list.</param>
/// <param name="Address">Full address as returned by the server.</param>
public sealed record PlaceResult(string Name, string Address, GeoPoint Location);

public sealed record NavigationRoute(IReadOnlyList<GeoPoint> Points, double DistanceMeters, double DurationSeconds);

/// <summary>The route shown on the dashboard map.</summary>
public sealed record ActiveRoute(string Destination, NavigationRoute Route, bool FromApproximateOrigin);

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
