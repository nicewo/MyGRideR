namespace MYG.RideR.Mobile.Interfaces;

/// <summary>Tells apart "no permission" and "location switched off" when live GPS cannot start.</summary>
public interface ILocationAvailability
{
    Task<bool> IsPermissionGrantedAsync();

    /// <summary>True when the platform GPS provider is switched on.</summary>
    bool IsProviderEnabled();
}
