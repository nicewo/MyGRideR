namespace MYG.RideR.Application.Navigation;

/// <summary>State shared by the dashboard and the search page. Kept in memory only.</summary>
public sealed class NavigationSession
{
    /// <summary>Where a new route starts; set by the dashboard when the search page is opened.</summary>
    public RouteOrigin? Origin { get; set; }

    public ActiveRoute? Route { get; set; }
}
