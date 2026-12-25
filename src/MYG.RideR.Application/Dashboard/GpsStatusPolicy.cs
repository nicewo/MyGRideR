namespace MYG.RideR.Application.Dashboard;

public enum GpsStatusLevel
{
    Good,
    Warning,
    Danger
}

/// <summary>Why live GPS could not be started. <see cref="None"/> means the feed started (or is trying to).</summary>
public enum GpsBlockReason
{
    None,
    PermissionDenied,
    LocationOff
}

public readonly record struct GpsStatusDisplay(string Text, GpsStatusLevel Level);

/// <summary>Chooses the top-bar GPS status text and level from the real state (permission, provider, fix, search time).</summary>
public static class GpsStatusPolicy
{
    /// <summary>After this long without a fix the text says the signal is weak instead of plain searching.</summary>
    public static readonly TimeSpan WeakSignalAfter = TimeSpan.FromSeconds(60);

    /// <param name="blockReason">Why the feed could not start; takes precedence over everything else.</param>
    /// <param name="quality">Quality of the latest sample; <see cref="GpsQuality.NoFix"/> while no fix is held.</param>
    /// <param name="searchingFor">Time since the current search began (reset when a fix is lost).</param>
    /// <param name="hasApproximate">An approximate (network) position is shown instead of a fix.</param>
    public static GpsStatusDisplay Resolve(GpsBlockReason blockReason, GpsQuality quality, TimeSpan searchingFor, bool hasApproximate = false)
    {
        switch (blockReason)
        {
            case GpsBlockReason.PermissionDenied:
                return new GpsStatusDisplay("Konum izni yok", GpsStatusLevel.Danger);
            case GpsBlockReason.LocationOff:
                return new GpsStatusDisplay("Konum kapalı", GpsStatusLevel.Danger);
        }

        return quality switch
        {
            GpsQuality.Good => new GpsStatusDisplay("GPS iyi", GpsStatusLevel.Good),
            GpsQuality.Fair or GpsQuality.Poor => new GpsStatusDisplay("GPS zayıf", GpsStatusLevel.Warning),
            _ when hasApproximate => new GpsStatusDisplay("Yaklaşık konum · uydu aranıyor", GpsStatusLevel.Warning),
            _ when searchingFor > WeakSignalAfter => new GpsStatusDisplay("Sinyal zayıf, açık alana çık", GpsStatusLevel.Warning),
            _ => new GpsStatusDisplay("Uydu aranıyor", GpsStatusLevel.Warning)
        };
    }
}
