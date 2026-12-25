using MYG.RideR.Application.Dashboard;

namespace MYG.RideR.Mobile.Services;

/// <summary>"Ekranı açık tut" tercihinin kalıcı ayarı.</summary>
public static class KeepScreenOnSettings
{
    private const string ModeKey = "keep_screen_on_mode";

    public static KeepScreenOnMode Mode
    {
        get => KeepScreenOnPolicy.Normalize(Preferences.Default.Get(ModeKey, (int)KeepScreenOnPolicy.Default));
        set => Preferences.Default.Set(ModeKey, (int)value);
    }
}
