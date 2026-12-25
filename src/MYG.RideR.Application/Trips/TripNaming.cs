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

    /// <summary>A named trip shows its date in the details line instead of the title.</summary>
    public static string Details(string? name, DateTimeOffset localStart, string stats) =>
        name is null ? stats : $"{DateText(localStart)} · {stats}";

    public static string DeleteConfirmation(string? name, DateTimeOffset localStart, double distanceKm)
    {
        var trip = name is null ? DateText(localStart) : $"\"{name}\" ({DateText(localStart)})";
        return $"{trip}, {distanceKm:0.0} km sürüşü silinecek. Bu işlem geri alınamaz.";
    }
}
