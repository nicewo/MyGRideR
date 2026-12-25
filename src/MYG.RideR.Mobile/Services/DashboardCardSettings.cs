using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.Mobile.Services;

public static class DashboardCardSettings
{
    public static IReadOnlyList<DashboardCard> Load() =>
        DashboardCards.Parse(Preferences.Default.Get(DashboardCards.PreferenceKey, string.Empty));

    public static void Save(IReadOnlyList<DashboardCard> cards) =>
        Preferences.Default.Set(DashboardCards.PreferenceKey, DashboardCards.Serialize(cards));
}
