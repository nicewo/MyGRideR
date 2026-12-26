using Android.Content;
using Android.OS;
using AndroidX.Core.Content;
using MYG.RideR.Application.Abstractions;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

public sealed class AndroidKeepAliveHost : IKeepAliveHost
{
    private static readonly TimeSpan StartTimeout = TimeSpan.FromSeconds(10);

    public async Task StartAsync(string notificationText, CancellationToken ct = default)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu)
        {
            // Denial is fine: the service still runs, only its notification is hidden.
            await MainThread.InvokeOnMainThreadAsync(() => Permissions.RequestAsync<Permissions.PostNotifications>());
        }

        // Not returned from the lambda: that would await it without the time limit below.
        var started = Task.FromResult(false);
        await MainThread.InvokeOnMainThreadAsync(() =>
        {
            started = RecordingForegroundService.PrepareStart(notificationText);
            ContextCompat.StartForegroundService(Platform.AppContext, ServiceIntent());
        });

        try
        {
            // The service reports from OnStartCommand whether Android let it go to the foreground.
            if (!await started.WaitAsync(StartTimeout, ct))
                throw new InvalidOperationException("Foreground service was refused.");
        }
        catch
        {
            await StopAsync(CancellationToken.None);
            throw;
        }
    }

    public Task UpdateAsync(string notificationText, CancellationToken ct = default) =>
        MainThread.InvokeOnMainThreadAsync(() => RecordingForegroundService.UpdateText(notificationText));

    public Task StopAsync(CancellationToken ct = default)
    {
        Platform.AppContext.StopService(ServiceIntent());
        return Task.CompletedTask;
    }

    private static Intent ServiceIntent() => new(Platform.AppContext, typeof(RecordingForegroundService));
}
