using System.Globalization;

namespace MYG.RideR.Application.Dashboard;

public static class MapCacheText
{
    public static string From(long bytes) =>
        string.Create(CultureInfo.GetCultureInfo("tr-TR"), $"Harita önbelleği: {bytes / (1024d * 1024d):0.#} MB");
}
