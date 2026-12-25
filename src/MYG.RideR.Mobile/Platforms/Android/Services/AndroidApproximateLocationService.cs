using Android.Content;
using Android.Locations;
using Android.OS;
using MYG.RideR.Application.Abstractions;
using AndroidLocation = Android.Locations.Location;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

/// <summary>Fused (Android 12+) or network provider of LocationManager; no Google Play Services.</summary>
public sealed class AndroidApproximateLocationService : Java.Lang.Object, IApproximateLocationService, ILocationListener
{
    private const long IntervalMs = 2000;
    private LocationManager? _manager;

    public event Action<ApproximateLocation>? ApproximateLocationChanged;

    public bool Start()
    {
        _manager ??= (LocationManager?)Platform.AppContext.GetSystemService(Context.LocationService);
        if (_manager is null)
            return false;

        try
        {
            var provider = OperatingSystem.IsAndroidVersionAtLeast(31) && _manager.HasProvider(LocationManager.FusedProvider)
                ? LocationManager.FusedProvider
                : LocationManager.NetworkProvider;
            if (!_manager.IsProviderEnabled(provider))
                return false;

            _manager.RequestLocationUpdates(provider, IntervalMs, 0f, this, Looper.MainLooper);

            var last = _manager.GetLastKnownLocation(provider);
            if (last is not null)
                OnLocationChanged(last);
            return true;
        }
        catch (Exception ex) when (ex is Java.Lang.SecurityException or Java.Lang.IllegalArgumentException)
        {
            // Permission revoked or the provider does not exist on this device.
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
    }

    public void Stop() => _manager?.RemoveUpdates(this);

    public void OnLocationChanged(AndroidLocation location)
    {
        // Without an accuracy there is no radius to draw.
        if (!location.HasAccuracy || location.Accuracy <= 0)
            return;

        var ageNanos = Math.Max(0, SystemClock.ElapsedRealtimeNanos() - location.ElapsedRealtimeNanos);
        ApproximateLocationChanged?.Invoke(new ApproximateLocation(
            location.Latitude,
            location.Longitude,
            location.Accuracy,
            TimeSpan.FromTicks(ageNanos / 100)));
    }

    public void OnProviderDisabled(string provider) { }

    public void OnProviderEnabled(string provider) { }

    public void OnStatusChanged(string? provider, Availability status, Bundle? extras) { }
}
