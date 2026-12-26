namespace MYG.RideR.Mobile;

using MYG.RideR.Mobile.Views;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute(nameof(TripsPage), typeof(TripsPage));
        Routing.RegisterRoute(nameof(StatisticsPage), typeof(StatisticsPage));
        Routing.RegisterRoute(nameof(SettingsPage), typeof(SettingsPage));
        Routing.RegisterRoute(nameof(DashboardCardsPage), typeof(DashboardCardsPage));
        Routing.RegisterRoute(nameof(RouteSearchPage), typeof(RouteSearchPage));
        Routing.RegisterRoute(nameof(GroupRidePage), typeof(GroupRidePage));
        Routing.RegisterRoute("tripdetail", typeof(TripDetailPage));
    }
}
