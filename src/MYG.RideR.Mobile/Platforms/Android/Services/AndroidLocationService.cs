using Android.Content;
using Android.Locations;
using Android.OS;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Core.Domain;
using AndroidLocation = Android.Locations.Location;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

/// <summary>
/// GPS provider directly via LocationManager, 1 s interval and minDistance = 0.
/// MAUI's Geolocation listener registered with minUpdateDistance=50 m, so a slow or stopped bike got no fixes
/// and the dashboard looked like it had no satellites.
/// </summary>
public sealed class AndroidLocationService : Java.Lang.Object, ILocationService, ILocationListener
{
    private const long IntervalMs = 1000;
    private LocationManager? _manager;
    private bool _listening;

    public event Action<LocationSample>? LocationChanged;

    public async Task<bool> StartAsync(CancellationToken cancellationToken = default)
    {
        if (_listening)
            return true;

        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
            return false;

        return await MainThread.InvokeOnMainThreadAsync(() =>
        {
            _manager ??= (LocationManager?)Platform.AppContext.GetSystemService(Context.LocationService);
            if (_manager is null || !_manager.IsProviderEnabled(LocationManager.GpsProvider))
                return false;

            try
            {
                _manager.RequestLocationUpdates(LocationManager.GpsProvider, IntervalMs, 0f, this, Looper.MainLooper);
                _listening = true;

                // Show something immediately if the chip has a recent fix (< 10 s old).
                var last = _manager.GetLastKnownLocation(LocationManager.GpsProvider);
                if (last is not null && SystemClock.ElapsedRealtimeNanos() - last.ElapsedRealtimeNanos < 10_000_000_000L)
                    OnLocationChanged(last);
            }
            catch (Java.Lang.SecurityException ex)
            {
                System.Diagnostics.Debug.WriteLine(ex);
                _listening = false;
            }

            return _listening;
        });
    }

    public Task StopAsync(CancellationToken cancellationToken = default)
    {
        if (!_listening)
            return Task.CompletedTask;

        _listening = false;
        return MainThread.InvokeOnMainThreadAsync(() => _manager?.RemoveUpdates(this));
    }

    public void OnLocationChanged(AndroidLocation location)
    {
        try
        {
            LocationChanged?.Invoke(new LocationSample(
                location.Latitude,
                location.Longitude,
                DateTimeOffset.FromUnixTimeMilliseconds(location.Time),
                location.HasSpeed && location.Speed >= 0 ? location.Speed : null,
                location.HasAccuracy && location.Accuracy >= 0 ? location.Accuracy : null,
                location.HasAltitude && double.IsFinite(location.Altitude) ? location.Altitude : null,
                location.HasBearing && location.Bearing >= 0 && location.Bearing <= 360 ? location.Bearing : null));
        }
        catch (ArgumentOutOfRangeException)
        {
            // Invalid fix from the platform; skip it.
        }
    }

    public void OnProviderDisabled(string provider) { }

    public void OnProviderEnabled(string provider) { }

    public void OnStatusChanged(string? provider, Availability status, Bundle? extras) { }
}
