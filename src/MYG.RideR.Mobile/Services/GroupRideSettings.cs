using MYG.RideR.Application.Groups;
using MYG.RideR.Application.Navigation;

namespace MYG.RideR.Mobile.Services;

/// <summary>Grup sürüşünün kalıcı ayarları. Sunucu adresinde yalnız https kabul edilir.</summary>
public static class GroupRideSettings
{
    private const string AddressKey = "group_relay_url";
    private const string NicknameKey = "group_nickname";
    private const string ColorKey = "group_color";
    private const string ConsentKey = "group_sharing_consent";

    public static string Address
    {
        get
        {
            NavigationServers.TryNormalize(
                Preferences.Default.Get(AddressKey, GroupRelayOptions.DefaultAddress),
                GroupRelayOptions.DefaultAddress,
                out var url);
            return url;
        }
        set
        {
            // Varsayılan adres saklanmaz; ileride değişirse uygulama yenisini kullanır.
            if (value == GroupRelayOptions.DefaultAddress)
                Preferences.Default.Remove(AddressKey);
            else
                Preferences.Default.Set(AddressKey, value);
        }
    }

    public static string Nickname
    {
        get => Preferences.Default.Get(NicknameKey, string.Empty);
        set => Preferences.Default.Set(NicknameKey, value);
    }

    public static int Color
    {
        get => Preferences.Default.Get(ColorKey, 0);
        set => Preferences.Default.Set(ColorKey, value);
    }

    public static bool SharingConsentGiven
    {
        get => Preferences.Default.Get(ConsentKey, false);
        set => Preferences.Default.Set(ConsentKey, value);
    }
}
