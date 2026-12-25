namespace MYG.RideR.Application.Navigation;

/// <summary>Base addresses of the search and routing servers.</summary>
public sealed record NavigationServers(string Nominatim, string Osrm)
{
    public const string DefaultNominatim = "https://nominatim.openstreetmap.org";
    public const string DefaultOsrm = "https://router.project-osrm.org";

    public static NavigationServers Default { get; } = new(DefaultNominatim, DefaultOsrm);

    /// <summary>Accepts an https base address; empty input means <paramref name="fallback"/>.</summary>
    public static bool TryNormalize(string? input, string fallback, out string url)
    {
        url = fallback;
        var text = input?.Trim();
        if (string.IsNullOrEmpty(text))
            return true;

        if (!Uri.TryCreate(text, UriKind.Absolute, out var uri)
            || uri.Scheme != Uri.UriSchemeHttps
            || uri.Host.Length == 0
            || uri.UserInfo.Length > 0
            || uri.Query.Length > 0
            || uri.Fragment.Length > 0)
        {
            return false;
        }

        url = uri.AbsoluteUri.TrimEnd('/');
        return true;
    }
}
