using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Application.Navigation;

public sealed record SearchOutcome(IReadOnlyList<PlaceResult> Results, string Message);

/// <param name="Error">Null when the route was stored in the session.</param>
public sealed record RouteOutcome(string? Error)
{
    public bool Success => Error is null;
}

/// <summary>Search and route selection with their user messages. Nothing is sent unless one of these is called.</summary>
public sealed class RoutePlanner
{
    public const string PrivacyNotice = "Aranan adres ve konumun OpenStreetMap ve OSRM sunucularına gönderilir.";
    public const string EmptyQueryMessage = "Aranacak adresi yazın.";
    public const string NoResultMessage = "Sonuç bulunamadı.";
    public const string NoOriginMessage = "Konumun henüz alınamadı. Gösterge ekranında konum bekleyip tekrar deneyin.";

    private readonly INavigationService _service;
    private readonly NavigationSession _session;

    public RoutePlanner(INavigationService service, NavigationSession session)
    {
        _service = service;
        _session = session;
    }

    public async Task<SearchOutcome> SearchAsync(string? query, CancellationToken cancellationToken = default)
    {
        var text = query?.Trim();
        if (string.IsNullOrEmpty(text))
            return new SearchOutcome([], EmptyQueryMessage);

        try
        {
            var results = await _service.SearchAsync(text, cancellationToken);
            return new SearchOutcome(results, results.Count == 0 ? NoResultMessage : string.Empty);
        }
        catch (NavigationException ex)
        {
            return new SearchOutcome([], ex.Message);
        }
    }

    public async Task<RouteOutcome> RouteToAsync(PlaceResult destination, CancellationToken cancellationToken = default)
    {
        if (_session.Origin is not { } origin)
            return new RouteOutcome(NoOriginMessage);

        try
        {
            var route = await _service.GetRouteAsync(origin.Location, destination.Location, cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();
            _session.Route = new ActiveRoute(destination.Name, route, origin.IsApproximate)
            {
                Target = destination.Location
            };
            return new RouteOutcome((string?)null);
        }
        catch (NavigationException ex)
        {
            return new RouteOutcome(ex.Message);
        }
    }
}
