using MYG.RideR.Application.Navigation;

namespace MYG.RideR.Mobile.Services;

/// <summary>Arama ve rota sunucu adreslerinin kalıcı ayarı; yalnız https kabul edilir.</summary>
public static class NavigationSettings
{
    private const string NominatimKey = "navigation_nominatim_url";
    private const string OsrmKey = "navigation_osrm_url";

    public static NavigationServers Servers
    {
        get => new(
            Read(NominatimKey, NavigationServers.DefaultNominatim),
            Read(OsrmKey, NavigationServers.DefaultOsrm));
        set
        {
            Write(NominatimKey, value.Nominatim, NavigationServers.DefaultNominatim);
            Write(OsrmKey, value.Osrm, NavigationServers.DefaultOsrm);
        }
    }

    private static string Read(string key, string fallback)
    {
        NavigationServers.TryNormalize(Preferences.Default.Get(key, fallback), fallback, out var url);
        return url;
    }

    // Varsayılan adres saklanmaz; ileride değişirse uygulama yenisini kullanır.
    private static void Write(string key, string value, string fallback)
    {
        if (value == fallback)
            Preferences.Default.Remove(key);
        else
            Preferences.Default.Set(key, value);
    }
}
