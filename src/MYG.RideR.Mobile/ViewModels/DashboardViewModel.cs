using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Application.Location;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Application.Trips;
using MYG.RideR.Core.Domain;
using MYG.RideR.Mobile.Interfaces;

namespace MYG.RideR.Mobile.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly ITripRecorder _tripRecorder;
    private readonly IClockService _clockService;
    private readonly ILiveLocationFeed _liveFeed;
    private readonly TimeProvider _timeProvider;
    private readonly ICrashLog _crashLog;
    private readonly IGnssStatusService _gnss;
    private readonly ITripRepository _tripRepository;
    private readonly ILocationAvailability _locationAvailability;
    private readonly GpsStatusTracker _gpsStatus;
    private bool _liveWanted;
    private bool _liveAcquired;
    private bool _foreground = true;
    private GpsBlockReason _blockReason;
    private readonly ApproximatePositionCoordinator _approximate;
    private readonly IBatteryOptimization _battery;
    private const string BatteryNoticeKey = "battery_notice_shown";
    private double? _lastCourse;
    private readonly SemaphoreSlim _liveGate = new(1, 1);
    private bool _recovered;
    [ObservableProperty]
    public partial int SpeedKmh { get; private set; }

    [ObservableProperty]
    public partial string Clock { get; private set; } = DateTime.Now.ToString("HH:mm:ss");

    [ObservableProperty]
    public partial string ClockShort { get; private set; } = DateTime.Now.ToString("HH:mm");

    [ObservableProperty]
    public partial string DateText { get; private set; } = FormatDate(DateTime.Now);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GpsSummaryText))]
    public partial string GpsStatus { get; private set; } = "Uydu aranıyor";

    [ObservableProperty]
    public partial Color GpsQualityColor { get; private set; } = ThemeColor("Warning", "#F4B860");

    public string GpsSummaryText => $"{GpsStatus} · {SatelliteText} · {AccuracyText}";

    [ObservableProperty]
    public partial int AltitudeM { get; private set; }

    [ObservableProperty]
    public partial string StopTime { get; private set; } = "00:00";

    [ObservableProperty]
    public partial string HeadingText { get; private set; } = "--";

    [ObservableProperty]
    public partial string CoordinateText { get; private set; } = "--";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GpsSummaryText))]
    public partial string AccuracyText { get; private set; } = "±--";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GpsSummaryText))]
    public partial string SatelliteText { get; private set; } = "--";

    [ObservableProperty]
    public partial string BatteryText { get; private set; } = "%--";

    [ObservableProperty]
    public partial string TripTime { get; private set; } = "00:00";

    [ObservableProperty]
    public partial double DistanceKm { get; private set; }

    [ObservableProperty]
    public partial int AverageSpeedKmh { get; private set; }

    [ObservableProperty]
    public partial int MaximumSpeedKmh { get; private set; }

    [ObservableProperty]
    public partial string OdometerText { get; private set; } = LiveReadout.OdometerText(0);

    [ObservableProperty]
    public partial int GaugeMaxKmh { get; private set; } = VehicleModes.MaxGaugeKmh(VehicleModes.Default);

    [ObservableProperty]
    public partial bool IsRecording { get; private set; }

    /// <summary>Sürüş sürüyor; bitmiş ama henüz kaydedilememiş sürüş sayılmaz.</summary>
    [ObservableProperty]
    public partial bool IsRideInProgress { get; private set; }

    [ObservableProperty]
    public partial string RecordButtonText { get; private set; } = "BAŞLAT";

    [ObservableProperty]
    public partial bool IsBusy { get; private set; }

    public DashboardViewModel(
        ITripRecorder tripRecorder,
        IClockService clockService,
        ILiveLocationFeed liveFeed,
        TimeProvider timeProvider,
        ICrashLog crashLog,
        IGnssStatusService gnss,
        ITripRepository tripRepository,
        ILocationAvailability locationAvailability,
        IApproximateLocationService approximateLocation,
        IBatteryOptimization battery)
    {
        _battery = battery;
        _approximate = new ApproximatePositionCoordinator(approximateLocation, timeProvider);
        _approximate.Changed += Approximate_Changed;
        _locationAvailability = locationAvailability;
        _gpsStatus = new GpsStatusTracker(timeProvider);
        _tripRepository = tripRepository;
        _gnss = gnss;
        _crashLog = crashLog;
        _liveFeed = liveFeed;
        _tripRecorder = tripRecorder;
        _clockService = clockService;
        _timeProvider = timeProvider;
    }

    public void StartClock()
    {
        _clockService.TimeChanged -= ClockService_TimeChanged;
        _clockService.TimeChanged += ClockService_TimeChanged;
        _clockService.Start();
    }

    public void StopClock()
    {
        _clockService.TimeChanged -= ClockService_TimeChanged;
        _clockService.Stop();
    }

    private void ClockService_TimeChanged(DateTime now)
    {
        MainThread.BeginInvokeOnMainThread(() =>
        {
            Clock = now.ToString("HH:mm:ss");
            ClockShort = now.ToString("HH:mm");
            DateText = FormatDate(now);
            Refresh();
            _ = UpdateGpsStateAsync();
        });
    }

    private static string FormatDate(DateTime d) =>
        d.ToString("d MMMM yyyy dddd", new System.Globalization.CultureInfo("tr-TR"));

    [RelayCommand]
    public async Task InitializeAsync()
    {
        Refresh();
        GaugeMaxKmh = VehicleModes.MaxGaugeKmh(
            (VehicleMode)Preferences.Default.Get("vehicle_mode", (int)VehicleModes.Default));
        await RefreshOdometerAsync();

        if (_recovered)
            return;
        _recovered = true;

        try
        {
            if (await _tripRecorder.RecoverUnfinishedAsync() > 0)
                ShowRecordingError("Yarım kalan sürüş kaydedildi");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _crashLog.Record(ex, "Recover unfinished trips");
        }
    }

    [RelayCommand]
    public async Task ToggleRecordingAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var starting = _tripRecorder.CurrentTrip is null;
        try
        {
            IsBusy = true;
            if (starting)
            {
                await _tripRecorder.StartAsync();
                NotifyBatteryRestriction();
            }
            else
            {
                await _tripRecorder.StopAsync();
                await RefreshOdometerAsync();
            }
        }
        catch (InvalidOperationException ex)
        {
            _crashLog.Record(ex, starting ? "Recording start" : "Recording stop");
            ShowRecordingError(ex.Message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _crashLog.Record(ex, starting ? "Recording start" : "Recording stop");
            ShowRecordingError(starting
                ? $"Kayıt başlatılamadı: {ex.Message}"
                : "Kayıt kaydedilemedi, tekrar DURDUR'a bas");
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    // Kayıt başladıktan sonra çağrılır; hata kaydı etkilemez.
    private void NotifyBatteryRestriction()
    {
        try
        {
            if (!BatteryRestriction.ShouldNotify(_battery.IsExempt, Preferences.Default.Get(BatteryNoticeKey, false)))
                return;

            Preferences.Default.Set(BatteryNoticeKey, true);
            ShowToast(BatteryRestriction.RecordingNotice);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _crashLog.Record(ex, "Battery restriction notice");
        }
    }

    private async Task RefreshOdometerAsync()
    {
        try
        {
            var headers = await _tripRepository.ListHeadersAsync();
            OdometerText = LiveReadout.OdometerText(headers.Sum(h => h.DistanceKm));
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            _crashLog.Record(ex, "Odometer refresh");
        }
    }

    private static void ShowRecordingError(string message) => ShowToast(message);

    private static void ShowToast(string message) =>
        MainThread.BeginInvokeOnMainThread(() =>
            _ = CommunityToolkit.Maui.Alerts.Toast.Make(message, CommunityToolkit.Maui.Core.ToastDuration.Long).Show());

    private static Color ThemeColor(string key, string fallbackHex) =>
        Microsoft.Maui.Controls.Application.Current?.Resources.TryGetValue(key, out var value) == true && value is Color color
            ? color
            : Color.FromArgb(fallbackHex);

    private void Refresh()
    {
        var trip = _tripRecorder.CurrentTrip;
        IsRecording = trip is not null;
        IsRideInProgress = trip?.Status == TripStatus.Recording;
        RecordButtonText = trip?.Status == TripStatus.Completed ? "KAYDET" : IsRecording ? "DURDUR" : "BAŞLAT";

        if (trip is null)
        {
            var latestSpeed = _liveFeed.LatestSample?.SpeedMetersPerSecond;
            // With only an approximate position the last GPS speed is stale.
            SpeedKmh = _approximate.Current is null && latestSpeed is { } mps ? (int)Math.Round(mps * 3.6) : 0;
            return;
        }

        var summary = _tripRecorder.GetCurrentSummary(_timeProvider.GetUtcNow());
        if (summary is null)
            return;

        SpeedKmh = _approximate.Current is null ? (int)Math.Round(summary.CurrentSpeedKmh) : 0;
        DistanceKm = Math.Round(summary.DistanceKm, 2);
        AverageSpeedKmh = (int)Math.Round(summary.AverageSpeedKmh);
        MaximumSpeedKmh = (int)Math.Round(summary.MaximumSpeedKmh);
        TripTime = FormatSpan(summary.Duration);
        StopTime = FormatSpan(summary.StoppedDuration);
    }

    private static string FormatSpan(TimeSpan span) =>
        span.ToString(span.TotalHours >= 1 ? @"hh\:mm\:ss" : @"mm\:ss");

    public Task StartLiveAsync()
    {
        _liveWanted = true;
        _gpsStatus.RestartSearch();
        ApplyGpsStatus();
        return AcquireLiveAsync();
    }

    private async Task AcquireLiveAsync()
    {
        await _liveGate.WaitAsync();
        try
        {
            if (_liveAcquired || !_liveWanted)
            {
                return;
            }

            _liveFeed.SampleReceived += LiveFeed_SampleReceived;
            bool acquired;
            try
            {
                acquired = await _liveFeed.AcquireAsync();
            }
            catch (Exception)
            {
                acquired = false;
            }

            if (acquired)
            {
                _liveAcquired = true;
                _gnss.StatusChanged -= Gnss_StatusChanged;
                _gnss.StatusChanged += Gnss_StatusChanged;
                _gnss.Start();
                SetBlockReason(GpsBlockReason.None);
                if (_liveFeed.LatestSample is { } latest)
                {
                    ApplyLive(latest);
                }
            }
            else
            {
                _liveFeed.SampleReceived -= LiveFeed_SampleReceived;
                SetBlockReason(await GetBlockReasonAsync());
            }

            UpdateApproximate();
            ApplyGpsStatus();
        }
        finally
        {
            _liveGate.Release();
        }
    }

    public async Task StopLiveAsync()
    {
        _liveWanted = false;
        UpdateApproximate();
        await _liveGate.WaitAsync();
        try
        {
            if (!_liveAcquired)
            {
                return;
            }

            _liveAcquired = false;
            _liveFeed.SampleReceived -= LiveFeed_SampleReceived;
            _gnss.StatusChanged -= Gnss_StatusChanged;
            _gnss.Stop();
            SatelliteText = "--";
            await _liveFeed.ReleaseAsync();
        }
        finally
        {
            _liveGate.Release();
        }
    }

    // Shown as "used/visible", e.g. 8/14. Callback already arrives on the main thread.
    private void Gnss_StatusChanged(int used, int visible) =>
        SatelliteText = visible == 0 ? "--" : $"{used}/{visible}";

    private void LiveFeed_SampleReceived(LocationSample sample)
    {
        MainThread.BeginInvokeOnMainThread(() => ApplyLive(sample));
    }

    /// <summary>Raised on the main thread for every live sample: latitude, longitude, course (deg, nullable).</summary>
    public event Action<double, double, double?>? PositionChanged;

    /// <summary>Raised on the main thread: the approximate position to show on the map, or null to remove it.</summary>
    public event Action<ApproximateLocation?>? ApproximateChanged;

    /// <summary>The approximate position is only listened to while the app is in the foreground.</summary>
    public void SetForeground(bool foreground)
    {
        _foreground = foreground;
        UpdateApproximate();
    }

    private void UpdateApproximate() =>
        _approximate.SetActive(_liveWanted && _liveAcquired && _foreground && _blockReason == GpsBlockReason.None);

    private void Approximate_Changed(ApproximateLocation? location)
    {
        ApproximateChanged?.Invoke(location);
        ApplyGpsStatus();
        Refresh();
    }

    private void SetBlockReason(GpsBlockReason reason)
    {
        _blockReason = reason;
        _gpsStatus.SetBlockReason(reason);
    }

    public IReadOnlyList<(double Lat, double Lon)> GetCurrentRoutePoints() => _tripRecorder.GetCurrentRoutePoints();

    /// <summary>Start of a new route: GPS fix, else the approximate position, else null.</summary>
    public RouteOrigin? GetRouteOrigin() =>
        RouteOrigin.Select(_gpsStatus.HasFix ? _liveFeed.LatestSample : null, _approximate.Current);

    private void ApplyLive(LocationSample sample)
    {
        CoordinateText = LiveReadout.CoordinateText(sample.Latitude, sample.Longitude);

        if (sample.AltitudeMeters is { } altitude)
        {
            AltitudeM = (int)Math.Round(altitude);
        }

        var moving = sample.SpeedMetersPerSecond is not { } mps || mps * 3.6 >= TripSummary.StopSpeedThresholdKmh;
        if (moving && sample.CourseDegrees is { } course)
        {
            _lastCourse = course;
        }

        HeadingText = LiveReadout.HeadingText(_lastCourse);
        AccuracyText = LiveReadout.AccuracyText(sample.AccuracyMeters);
        _gpsStatus.ReportSample(LiveReadout.GpsQuality(sample.AccuracyMeters));
        _approximate.ReportGpsFix();
        ApplyGpsStatus();
        PositionChanged?.Invoke(sample.Latitude, sample.Longitude, _lastCourse);
        Refresh();
    }

    private async Task<GpsBlockReason> GetBlockReasonAsync()
    {
        if (!await _locationAvailability.IsPermissionGrantedAsync())
            return GpsBlockReason.PermissionDenied;

        return _locationAvailability.IsProviderEnabled() ? GpsBlockReason.None : GpsBlockReason.LocationOff;
    }

    // Runs once a second from the clock: notices a lost fix, location switched off/on and a later permission grant.
    private async Task UpdateGpsStateAsync()
    {
        try
        {
            // Skipped while a start or stop is in progress (possibly waiting for the permission dialog).
            if (_liveWanted && _liveGate.CurrentCount > 0)
            {
                var reason = await GetBlockReasonAsync();
                SetBlockReason(reason);
                if (!_liveAcquired && reason == GpsBlockReason.None)
                    await AcquireLiveAsync();
            }

            UpdateApproximate();
            ApplyGpsStatus();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private void ApplyGpsStatus()
    {
        var display = _gpsStatus.Evaluate(_approximate.Current is not null);
        GpsStatus = display.Text;
        GpsQualityColor = display.Level switch
        {
            GpsStatusLevel.Good => ThemeColor("Success", "#00D26A"),
            GpsStatusLevel.Warning => ThemeColor("Warning", "#F4B860"),
            _ => ThemeColor("Danger", "#F36B7F")
        };

        if (!_gpsStatus.HasFix)
        {
            AccuracyText = LiveReadout.AccuracyText(null);
        }
    }
}
