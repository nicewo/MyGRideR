using Android.Content;
using Android.Content.PM;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

/// <summary>Result of a PackageInstaller session commit. Shows Android's confirmation when user action is required.</summary>
[BroadcastReceiver(Enabled = true, Exported = false)]
public sealed class UpdateInstallReceiver : BroadcastReceiver
{
    public override void OnReceive(Context? context, Intent? intent)
    {
        if (context is null || intent is null)
            return;

        var status = intent.GetIntExtra(PackageInstaller.ExtraStatus, int.MinValue);
        if (status == (int)PackageInstallStatus.PendingUserAction)
        {
            var confirm = GetConfirmIntent(intent);
            if (confirm is null)
                return;

            confirm.AddFlags(ActivityFlags.NewTask);
            try
            {
                context.StartActivity(confirm);
            }
            catch (Exception ex)
            {
                // Blocked when the app is in background; the updater retries interactively on next resume.
                System.Diagnostics.Debug.WriteLine($"Update confirmation could not be shown: {ex}");
            }

            return;
        }

        if (status != (int)PackageInstallStatus.Success)
        {
            var message = intent.GetStringExtra(PackageInstaller.ExtraStatusMessage);
            System.Diagnostics.Debug.WriteLine($"Update install failed: status={status} {message}");
        }
    }

    private static Intent? GetConfirmIntent(Intent intent)
    {
        if (OperatingSystem.IsAndroidVersionAtLeast(33))
            return intent.GetParcelableExtra(Intent.ExtraIntent, Java.Lang.Class.FromType(typeof(Intent))) as Intent;

#pragma warning disable CA1422, CS0618
        return intent.GetParcelableExtra(Intent.ExtraIntent) as Intent;
#pragma warning restore CA1422, CS0618
    }
}
