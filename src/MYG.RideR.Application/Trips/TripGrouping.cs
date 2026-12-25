namespace MYG.RideR.Application.Trips;

public sealed record TripGroup(string Title, IReadOnlyList<TripHeader> Trips);

/// <summary>Trip list groups: today, earlier this week (Monday based), then one group per month; newest first.</summary>
public static class TripGrouping
{
    public const string Today = "Bugün";
    public const string ThisWeek = "Bu hafta";

    // Fixed names: the device culture must not change the Turkish interface.
    private static readonly string[] Months =
    [
        "Ocak", "Şubat", "Mart", "Nisan", "Mayıs", "Haziran",
        "Temmuz", "Ağustos", "Eylül", "Ekim", "Kasım", "Aralık"
    ];

    public static IReadOnlyList<TripGroup> Group(IEnumerable<TripHeader> headers, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(zone);

        var today = StatisticsCalculator.LocalDate(now, zone);
        var weekStart = StatisticsCalculator.WeekStart(today);

        return headers
            .OrderByDescending(h => h.StartedAt)
            .GroupBy(h => Title(StatisticsCalculator.LocalDate(h.StartedAt, zone), today, weekStart))
            .Select(g => new TripGroup(g.Key, g.ToList()))
            .ToList();
    }

    private static string Title(DateOnly date, DateOnly today, DateOnly weekStart)
    {
        // A date after today (clock was changed) is listed with today's trips.
        if (date >= today)
            return Today;

        return date >= weekStart ? ThisWeek : $"{Months[date.Month - 1]} {date.Year}";
    }
}
