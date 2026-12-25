using Android.Content;
using Android.OS;
using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

public sealed class AndroidBatteryOptimization : IBatteryOptimization
{
    public bool IsSupported => true;

    public bool IsExempt
    {
        get
        {
            var context = Platform.AppContext;
            var manager = (PowerManager?)context.GetSystemService(Context.PowerService);
            return manager is not null && manager.IsIgnoringBatteryOptimizations(context.PackageName);
        }
    }

    // Yalnızca listeyi açar; REQUEST_IGNORE_BATTERY_OPTIMIZATIONS izni istemez.
    public bool OpenSettings()
    {
        try
        {
            var intent = new Intent(global::Android.Provider.Settings.ActionIgnoreBatteryOptimizationSettings);
            intent.AddFlags(ActivityFlags.NewTask);
            Platform.AppContext.StartActivity(intent);
            return true;
        }
        catch (ActivityNotFoundException ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            return false;
        }
    }
}
