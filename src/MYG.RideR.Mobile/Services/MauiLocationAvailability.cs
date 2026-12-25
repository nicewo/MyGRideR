using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.Services;

/// <summary>Non-Android fallback: permission is checked through MAUI; the provider state is not queried.</summary>
public sealed class MauiLocationAvailability : ILocationAvailability
{
    public async Task<bool> IsPermissionGrantedAsync() =>
        await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>() == PermissionStatus.Granted;

    public bool IsProviderEnabled() => true;
}
