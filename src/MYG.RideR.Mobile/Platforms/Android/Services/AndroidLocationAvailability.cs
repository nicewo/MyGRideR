using Android.Content;
using Android.Locations;
using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

public sealed class AndroidLocationAvailability : ILocationAvailability
{
    public async Task<bool> IsPermissionGrantedAsync() =>
        await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>() == PermissionStatus.Granted;

    public bool IsProviderEnabled()
    {
        var manager = (LocationManager?)Platform.AppContext.GetSystemService(Context.LocationService);
        return manager is not null && manager.IsProviderEnabled(LocationManager.GpsProvider);
    }
}
