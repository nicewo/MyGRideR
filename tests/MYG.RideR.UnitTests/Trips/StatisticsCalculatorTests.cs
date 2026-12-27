using MYG.RideR.Application.Trips;

namespace MYG.RideR.UnitTests.Trips;

public sealed class StatisticsCalculatorTests
{
    // Fixed UTC+3 zone so results do not depend on the machine.
    private static readonly TimeZoneInfo Zone =
        TimeZoneInfo.CreateCustomTimeZone("test+3", TimeSpan.FromHours(3), "test+3", "test+3");

    // Thursday 17 December 2026, 12:00 local.
    private static readonly DateTimeOffset Now = Local(2026, 12, 17, 12);

    private static DateTimeOffset Local(int y, int m, int d, int h = 10, int min = 0) =>
        new(y, m, d, h, min, 0, TimeSpan.FromHours(3));

    private static TripHeader Trip(DateTimeOffset start, double km = 10, double max = 80, int minutes = 30) =>
        new(Guid.NewGuid(), start.ToUniversalTime(), start.ToUniversalTime().AddMinutes(minutes), km, max, TimeSpan.Zero);

    [Theory]
    [InlineData(2026, 12, 14, 2026, 12, 14)] // Monday
    [InlineData(2026, 12, 20, 2026, 12, 14)] // Sunday
    [InlineData(2027, 1, 1, 2026, 12, 28)]   // year boundary
    public void Week_StartsOnMonday(int y, int m, int d, int ey, int em, int ed) =>
        Assert.Equal(new DateOnly(ey, em, ed), StatisticsCalculator.WeekStart(new DateOnly(y, m, d)));

    [Fact]
    public void EmptyList_GivesZeroTotalsAndNoRecords()
    {
        var report = StatisticsCalculator.Calculate([], Now, Zone);

        Assert.Equal(0, report.Total.TripCount);
        Assert.Equal(0, report.ThisWeek.TotalDistanceKm);
        Assert.Equal(TimeSpan.Zero, report.ThisMonth.TotalDuration);
        Assert.Null(report.Longest);
        Assert.Null(report.Fastest);
        Assert.Equal(8, report.Weeks.Count);
        Assert.All(report.Weeks, w => Assert.Equal(0, w.DistanceKm));
        Assert.Empty(TripGrouping.Group([], Now, Zone));
    }

    [Fact]
    public void Week_UsesLocalMondayMidnight()
    {
        var report = StatisticsCalculator.Calculate(
            [Trip(Local(2026, 12, 14, 0, 0), km: 5), Trip(Local(2026, 12, 13, 23, 59), km: 7)], Now, Zone);

        Assert.Equal(1, report.ThisWeek.TripCount);
        Assert.Equal(5, report.ThisWeek.TotalDistanceKm);
        Assert.Equal(TimeSpan.FromMinutes(30), report.ThisWeek.TotalDuration);
        Assert.Equal(12, report.ThisMonth.TotalDistanceKm);
    }

    [Fact]
    public void Month_UsesLocalDateAndYear()
    {
        var report = StatisticsCalculator.Calculate(
            [
                Trip(Local(2026, 12, 1, 0, 30), km: 1), // still November in UTC
                Trip(Local(2026, 11, 30, 23, 30), km: 2),
                Trip(Local(2025, 12, 17), km: 4)
            ], Now, Zone);

        Assert.Equal(1, report.ThisMonth.TotalDistanceKm);
        Assert.Equal(7, report.Total.TotalDistanceKm);
        Assert.Equal(3, report.Total.TripCount);
    }

    [Fact]
    public void Records_PickLongestAndFastest()
    {
        var longest = Trip(Local(2026, 10, 1), km: 200, max: 90);
        var fastest = Trip(Local(2026, 12, 17), km: 20, max: 140);

        var report = StatisticsCalculator.Calculate([fastest, longest], Now, Zone);

        Assert.Equal(longest, report.Longest);
        Assert.Equal(fastest, report.Fastest);
    }

    [Fact]
    public void Weeks_CoverLastEightWeeksOldestFirst()
    {
        var report = StatisticsCalculator.Calculate(
            [
                Trip(Local(2026, 12, 17), km: 3),
                Trip(Local(2026, 10, 26), km: 4),     // first day of the oldest week
                Trip(Local(2026, 10, 25, 23), km: 50) // just before the chart
            ], Now, Zone);

        Assert.Equal(new DateOnly(2026, 10, 26), report.Weeks[0].WeekStart);
        Assert.Equal(new DateOnly(2026, 12, 14), report.Weeks[^1].WeekStart);
        Assert.Equal(4, report.Weeks[0].DistanceKm);
        Assert.Equal(3, report.Weeks[^1].DistanceKm);
        Assert.Equal(7, report.Weeks.Sum(w => w.DistanceKm));
    }

    [Fact]
    public void Groups_AreTodayWeekThenMonthsNewestFirst()
    {
        var today = Trip(Local(2026, 12, 17, 0, 0));
        var yesterday = Trip(Local(2026, 12, 16, 23, 59));
        var monday = Trip(Local(2026, 12, 14, 0, 0));
        var lastSunday = Trip(Local(2026, 12, 13, 23, 59));
        var november = Trip(Local(2026, 11, 30));
        var lastYear = Trip(Local(2025, 12, 17));

        var groups = TripGrouping.Group([lastYear, monday, today, november, lastSunday, yesterday], Now, Zone);

        Assert.Equal(["Bugün", "Bu hafta", "Aralık 2026", "Kasım 2026", "Aralık 2025"], groups.Select(g => g.Title));
        Assert.Equal([yesterday, monday], groups[1].Trips);
        Assert.Equal([lastSunday], groups[2].Trips);
    }

    [Fact]
    public void Groups_WeekSpanningNewYearStaysThisWeek()
    {
        var groups = TripGrouping.Group(
            [Trip(Local(2026, 12, 28)), Trip(Local(2026, 12, 27))], Local(2027, 1, 1), Zone);

        Assert.Equal(["Bu hafta", "Aralık 2026"], groups.Select(g => g.Title));
    }

    [Fact]
    public void Stats_ShowsDistanceDurationAverageAndMaximum()
    {
        var text = TripNaming.Stats(30, TimeSpan.FromMinutes(50), TimeSpan.FromMinutes(20), 90);

        Assert.Equal($"{30.0:0.0} km · 00:50:00 · ort 60 km/h · max 90 km/h", text);
    }
}
