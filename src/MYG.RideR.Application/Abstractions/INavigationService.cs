using MYG.RideR.Application.Navigation;

namespace MYG.RideR.Application.Abstractions;

/// <summary>Address search and routing. Failures are reported as <see cref="NavigationException"/>.</summary>
public interface INavigationService
{
    Task<IReadOnlyList<PlaceResult>> SearchAsync(string query, CancellationToken cancellationToken = default);

    Task<NavigationRoute> GetRouteAsync(GeoPoint from, GeoPoint to, CancellationToken cancellationToken = default);
}
