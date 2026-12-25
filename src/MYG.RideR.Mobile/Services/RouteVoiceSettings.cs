namespace MYG.RideR.Mobile.Services;

/// <summary>Sesli dönüş uyarısının kalıcı ayarı; varsayılan kapalı.</summary>
public static class RouteVoiceSettings
{
    private const string EnabledKey = "route_voice_enabled";

    public static bool Enabled
    {
        get => Preferences.Default.Get(EnabledKey, false);
        set => Preferences.Default.Set(EnabledKey, value);
    }
}
