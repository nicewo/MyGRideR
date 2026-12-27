namespace MYG.RideR.Application.Trips;

/// <summary>Rules for user-given trip names and the texts derived from them.</summary>
public static class TripNaming
{
    public const int MaxLength = 60;

    /// <summary>Trimmed name of at most <see cref="MaxLength"/> characters; null when empty.</summary>
    public static string? Normalize(string? name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
            return null;

        if (trimmed.Length <= MaxLength)
            return trimmed;

        // Do not cut a surrogate pair (emoji) in half.
        var length = char.IsHighSurrogate(trimmed[MaxLength - 1]) ? MaxLength - 1 : MaxLength;
        return trimmed[..length].TrimEnd();
    }

    public static string DateText(DateTimeOffset localStart) => localStart.ToString("dd.MM.yyyy HH:mm");

    public static string Title(string? name, DateTimeOffset localStart) => name ?? DateText(localStart);

    public static string DurationText(TimeSpan duration) =>
        $"{(int)duration.TotalHours:00}:{duration.Minutes:00}:{duration.Seconds:00}";

    /// <summary>Distance, duration, average (stops excluded) and maximum speed of a list row.</summary>
    public static string Stats(double distanceKm, TimeSpan duration, TimeSpan stopped, double maximumSpeedKmh)
    {
        var average = TripSummary.MovingAverageKmh(distanceKm, duration, stopped, maximumSpeedKmh);
        return $"{distanceKm:0.0} km · {DurationText(duration)} · ort {average:0} km/h · max {maximumSpeedKmh:0} km/h";
    }

    /// <summary>A named trip shows its date in the details line instead of the title.</summary>
    public static string Details(string? name, DateTimeOffset localStart, string stats) =>
        name is null ? stats : $"{DateText(localStart)} · {stats}";

    public static string DeleteConfirmation(string? name, DateTimeOffset localStart, double distanceKm)
    {
        var trip = name is null ? DateText(localStart) : $"\"{name}\" ({DateText(localStart)})";
        return $"{trip}, {distanceKm:0.0} km sürüşü silinecek. Bu işlem geri alınamaz.";
    }
}
