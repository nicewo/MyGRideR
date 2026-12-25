using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.Mobile.Services;

/// <summary>Sesli hız uyarısının kalıcı ayarları. Alt çubuk ve Ayarlar sayfası aynı yeri kullanır.</summary>
public static class SpeedAlertSettings
{
    private const string EnabledKey = "speed_alert_enabled";
    private const string LimitKey = "speed_alert_limit_kmh";

    public static event Action? Changed;

    public static bool Enabled
    {
        get => Preferences.Default.Get(EnabledKey, false);
        set
        {
            Preferences.Default.Set(EnabledKey, value);
            Changed?.Invoke();
        }
    }

    public static int LimitKmh
    {
        get => SpeedAlertOptions.Normalize(Preferences.Default.Get(LimitKey, SpeedAlertOptions.DefaultLimitKmh));
        set
        {
            Preferences.Default.Set(LimitKey, SpeedAlertOptions.Normalize(value));
            Changed?.Invoke();
        }
    }
}
