namespace MYG.RideR.Application.Trips;

public sealed record WeekDistance(DateOnly WeekStart, double DistanceKm);

public sealed record StatisticsReport(
    TripStatistics ThisWeek,
    TripStatistics ThisMonth,
    TripStatistics Total,
    TripHeader? Longest,
    TripHeader? Fastest,
    IReadOnlyList<WeekDistance> Weeks);

/// <summary>Period statistics over trip headers. A trip belongs to the local day it started on; weeks start on Monday.</summary>
public static class StatisticsCalculator
{
    public const int ChartWeeks = 8;

    public static DateOnly LocalDate(DateTimeOffset instant, TimeZoneInfo zone) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, zone).DateTime);

    public static DateOnly WeekStart(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    public static StatisticsReport Calculate(IReadOnlyList<TripHeader> headers, DateTimeOffset now, TimeZoneInfo zone)
    {
        ArgumentNullException.ThrowIfNull(headers);
        ArgumentNullException.ThrowIfNull(zone);

        var today = LocalDate(now, zone);
        var weekStart = WeekStart(today);
        var dated = headers.Select(h => (Header: h, Date: LocalDate(h.StartedAt, zone))).ToList();

        var thisWeek = dated.Where(t => WeekStart(t.Date) == weekStart).Select(t => t.Header);
        var thisMonth = dated.Where(t => t.Date.Year == today.Year && t.Date.Month == today.Month).Select(t => t.Header);

        var weeks = Enumerable.Range(0, ChartWeeks)
            .Select(i => weekStart.AddDays(-7 * (ChartWeeks - 1 - i)))
            .Select(start => new WeekDistance(start, dated.Where(t => WeekStart(t.Date) == start).Sum(t => t.Header.DistanceKm)))
            .ToList();

        return new StatisticsReport(
            TripStatistics.Aggregate(thisWeek, now),
            TripStatistics.Aggregate(thisMonth, now),
            TripStatistics.Aggregate(headers, now),
            headers.Where(h => h.DistanceKm > 0).MaxBy(h => h.DistanceKm),
            headers.Where(h => h.MaximumSpeedKmh > 0).MaxBy(h => h.MaximumSpeedKmh),
            weeks);
    }
}
