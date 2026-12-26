using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using AndroidX.Core.App;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

/// <summary>
/// The one location foreground service, for trip recording and group sharing alike.
/// The static members are only touched on the main thread, like the service callbacks.
/// </summary>
[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeLocation)]
public sealed class RecordingForegroundService : Service
{
    private const string ChannelId = "ride_recording";
    private const int NotificationId = 1001;

    private static string _text = string.Empty;
    private static TaskCompletionSource<bool>? _starting;
    private static RecordingForegroundService? _running;

    /// <summary>The task completes with false when Android refuses the foreground start.</summary>
    internal static Task<bool> PrepareStart(string text)
    {
        _text = text;
        _starting = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        return _starting.Task;
    }

    /// <summary>Replaces the one notification; before the service is up, only the text is kept.</summary>
    internal static void UpdateText(string text)
    {
        _text = text;
        if (_running is { } service)
            NotificationManagerCompat.From(service)!.Notify(NotificationId, service.BuildNotification());
    }

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        try
        {
            EnsureChannel();
            ServiceCompat.StartForeground(this, NotificationId, BuildNotification(), (int)ForegroundService.TypeLocation);
            _running = this;
            _starting?.TrySetResult(true);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _starting?.TrySetResult(false);
            StopSelf();
        }

        return StartCommandResult.NotSticky;
    }

    public override void OnDestroy()
    {
        if (_running == this)
            _running = null;

        StopForeground(StopForegroundFlags.Remove);
        base.OnDestroy();
    }

    private Notification BuildNotification()
    {
        var openIntent = new Intent(this, typeof(MainActivity));
        openIntent.SetFlags(ActivityFlags.SingleTop);
        var pending = PendingIntent.GetActivity(
            this, 0, openIntent, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        return new NotificationCompat.Builder(this, ChannelId)
            .SetContentTitle("MYG RideR")!
            .SetContentText(_text)!
            .SetStyle(new NotificationCompat.BigTextStyle().BigText(_text))!
            .SetOngoing(true)!
            .SetOnlyAlertOnce(true)!
            .SetSmallIcon(Resource.Mipmap.appicon)!
            .SetContentIntent(pending)!
            .Build()!;
    }

    private void EnsureChannel()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O)
            return;

        var manager = (NotificationManager?)GetSystemService(NotificationService);
        if (manager is null || manager.GetNotificationChannel(ChannelId) is not null)
            return;

        manager.CreateNotificationChannel(
            new NotificationChannel(ChannelId, "Sürüş kaydı", NotificationImportance.Low));
    }
}
