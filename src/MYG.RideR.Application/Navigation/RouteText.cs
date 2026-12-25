using System.Globalization;

namespace MYG.RideR.Application.Navigation;

public static class RouteText
{
    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public static string Distance(double meters) =>
        meters < 999.5
            ? $"{Math.Round(meters)} m"
            : (meters / 1000).ToString(meters < 99_950 ? "0.0" : "0", Turkish) + " km";

    public static string Duration(double seconds)
    {
        var minutes = Math.Max(1, (int)Math.Round(seconds / 60));
        return minutes < 60 ? $"{minutes} dk" : $"{minutes / 60} sa {minutes % 60} dk";
    }

    public static string Summary(ActiveRoute route) =>
        $"{Distance(route.Route.DistanceMeters)} · {Duration(route.Route.DurationSeconds)}"
        + (route.FromApproximateOrigin ? " · yaklaşık konumdan" : string.Empty);
}
