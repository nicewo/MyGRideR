using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Updates;
using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.Platforms.Android.Services;

/// <summary>
/// Self-update from GitHub Releases (CI publishes "build-{versionCode}" with a signed APK), installed through
/// the PackageInstaller session API.
/// <para>
/// First update: Android asks once for "install unknown apps" and shows its "Install" confirmation.
/// After that MYG RideR is its own installer of record, so on Android 12+ later updates are installed silently
/// (USER_ACTION_NOT_REQUIRED) when the app goes to background. Older Android versions keep the one-tap confirmation.
/// </para>
/// Installing kills the process, so nothing is installed while a ride is recording or while the app is on screen
/// (unless the user pressed "Güncellemeyi denetle").
/// </summary>
public sealed class AndroidAppUpdater : IAppUpdater
{
    private const string LatestReleaseUrl = "https://api.github.com/repos/nicewo/MyGRideR/releases/latest";

    private readonly ITripRecorder _tripRecorder;
    private readonly HttpClient _http;
    private int _running;
    private string? _readyApkPath;
    private int _readyVersion;
    private bool _waitingForPermission;
    private bool _silentAttempted;
    private string _statusText = "Henüz denetlenmedi";

    public AndroidAppUpdater(ITripRecorder tripRecorder)
    {
        _tripRecorder = tripRecorder;
        _http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
        _http.DefaultRequestHeaders.UserAgent.ParseAdd("MYG-RideR-Updater/1.0");
        _http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public event EventHandler? StatusChanged;

    public string StatusText => _statusText;

    public bool NeedsAttention => _readyApkPath is not null || _waitingForPermission;

    public async Task CheckAsync(bool userInitiated = false, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref _running, 1) == 1)
            return;

        try
        {
            if (_tripRecorder.CurrentTrip is not null)
            {
                SetStatus("Kayıt sürerken güncelleme yapılmaz");
                return;
            }

            if (Connectivity.Current.NetworkAccess != NetworkAccess.Internet)
            {
                SetStatus("İnternet yok, güncelleme denetlenemedi");
                return;
            }

            var installed = int.TryParse(AppInfo.BuildString, out var code) ? code : 0;
            if (installed <= 1)
            {
                SetStatus("Geliştirici derlemesi: otomatik güncelleme kapalı");
                return;
            }

            SetStatus("Denetleniyor…");
            var json = await _http.GetStringAsync(LatestReleaseUrl, cancellationToken);
            var release = ReleaseInfo.Parse(json);
            if (release is null || !release.IsNewerThan(installed))
            {
                _readyApkPath = null;
                _waitingForPermission = false;
                SetStatus($"Güncel (1.0.{installed})");
                return;
            }

            var context = Platform.AppContext;
            var apkPath = await DownloadAsync(context, release, cancellationToken);
            _readyApkPath = apkPath;
            _readyVersion = release.VersionCode;

            if (_tripRecorder.CurrentTrip is not null)
            {
                SetStatus($"1.0.{release.VersionCode} indirildi, kayıt bitince kurulacak");
                return;
            }

            // Silent path: wait until the user leaves the app. If a silent attempt already happened and we are
            // still running the old version, it did not work: fall back to the interactive installer.
            if (!userInitiated && !_silentAttempted && CanInstallSilently(context))
            {
                SetStatus($"1.0.{release.VersionCode} hazır, uygulamadan çıkınca kurulacak");
                return;
            }

            await MainThread.InvokeOnMainThreadAsync(() => InstallInteractive(context, apkPath, release.VersionCode));
        }
        catch (Exception ex)
        {
            SetStatus("Güncelleme denetimi başarısız");
            System.Diagnostics.Debug.WriteLine($"Update check failed: {ex}");
        }
        finally
        {
            Interlocked.Exchange(ref _running, 0);
        }
    }

    public void OnAppBackgrounded()
    {
        var apkPath = _readyApkPath;
        if (apkPath is null || _silentAttempted || _tripRecorder.CurrentTrip is not null)
            return;

        var context = Platform.AppContext;
        if (!CanInstallSilently(context))
            return;

        _silentAttempted = true;
        _ = Task.Run(() =>
        {
            try
            {
                CommitSession(context, apkPath);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Silent update failed: {ex}");
            }
        });
    }

    private async Task<string> DownloadAsync(Context context, ReleaseInfo release, CancellationToken cancellationToken)
    {
        var dir = Path.Combine(context.CacheDir!.AbsolutePath, "updates");
        Directory.CreateDirectory(dir);
        var apkPath = Path.Combine(dir, $"myg-rider-{release.VersionCode}.apk");

        foreach (var old in Directory.GetFiles(dir))
        {
            if (!string.Equals(old, apkPath, StringComparison.Ordinal))
                TryDelete(old);
        }

        if (File.Exists(apkPath))
            return apkPath;

        SetStatus($"1.0.{release.VersionCode} indiriliyor…");
        var partPath = apkPath + ".part";
        await using (var source = await _http.GetStreamAsync(release.ApkUrl, cancellationToken))
        await using (var target = File.Create(partPath))
        {
            await source.CopyToAsync(target, cancellationToken);
        }

        File.Move(partPath, apkPath, overwrite: true);
        return apkPath;
    }

    private void InstallInteractive(Context context, string apkPath, int versionCode)
    {
        if (Build.VERSION.SdkInt >= BuildVersionCodes.O && context.PackageManager?.CanRequestPackageInstalls() != true)
        {
            // One-time: user allows "install unknown apps" for MYG RideR; App.OnResume checks again right away.
            _waitingForPermission = true;
            SetStatus("\"Bilinmeyen uygulamaları yükle\" iznini verip geri dönün");
            var settings = new Intent(
                global::Android.Provider.Settings.ActionManageUnknownAppSources,
                global::Android.Net.Uri.Parse("package:" + context.PackageName));
            settings.AddFlags(ActivityFlags.NewTask);
            context.StartActivity(settings);
            return;
        }

        _waitingForPermission = false;
        SetStatus($"1.0.{versionCode} kuruluyor…");
        CommitSession(context, apkPath);
    }

    /// <summary>
    /// Android 12+: silent when we are the installer of record (true after the first self-update) and the
    /// "install unknown apps" permission is granted.
    /// </summary>
    private static bool CanInstallSilently(Context context)
    {
        if (!OperatingSystem.IsAndroidVersionAtLeast(31))
            return false;

        var pm = context.PackageManager;
        if (pm is null || !pm.CanRequestPackageInstalls())
            return false;

        try
        {
            var source = pm.GetInstallSourceInfo(context.PackageName!);
            return string.Equals(source.InstallingPackageName, context.PackageName, StringComparison.Ordinal);
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void CommitSession(Context context, string apkPath)
    {
        var installer = context.PackageManager!.PackageInstaller;
        var parameters = new PackageInstaller.SessionParams(PackageInstallMode.FullInstall);
        parameters.SetAppPackageName(context.PackageName);
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            parameters.SetRequireUserAction((int)PackageInstallUserAction.NotRequired);

        var sessionId = installer.CreateSession(parameters);
        using var session = installer.OpenSession(sessionId);
        var length = new FileInfo(apkPath).Length;
        using (var input = File.OpenRead(apkPath))
        using (var output = session.OpenWrite("base.apk", 0, length)!)
        {
            input.CopyTo(output);
            session.Fsync(output);
        }

        var intent = new Intent(context, typeof(UpdateInstallReceiver));
        var flags = PendingIntentFlags.UpdateCurrent;
        if (OperatingSystem.IsAndroidVersionAtLeast(31))
            flags |= PendingIntentFlags.Mutable;
        var pending = PendingIntent.GetBroadcast(context, sessionId, intent, flags)!;
        session.Commit(pending.IntentSender!);
    }

    private void SetStatus(string text)
    {
        _statusText = text;
        StatusChanged?.Invoke(this, EventArgs.Empty);
    }

    private static void TryDelete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
