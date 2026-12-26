using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Dashboard;
using MYG.RideR.Application.Diagnostics;
using MYG.RideR.Application.Groups;
using MYG.RideR.Application.Navigation;
using MYG.RideR.Mobile.Interfaces;
using MYG.RideR.Mobile.Services;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ICrashLog _crashLog;
    private readonly IErrorReporter _errorReporter;
    private readonly IAppUpdater _appUpdater;
    private readonly SpeechService _speech;

    [ObservableProperty]
    private string _crashLogStatus = CrashLogStatusText.From(null);

    [ObservableProperty]
    private string _reportEmail = string.Empty;

    [ObservableProperty]
    private string _updateStatus;

    public SettingsViewModel(ICrashLog crashLog, IErrorReporter errorReporter, IAppUpdater appUpdater, SpeechService speech,
        IBatteryOptimization battery, IMapTileCache tileCache, IGroupRideService groups, GroupRelayOptions groupOptions)
    {
        _groups = groups;
        _groupOptions = groupOptions;
        _tileCache = tileCache;
        _battery = battery;
        _speech = speech;
        _crashLog = crashLog;
        _errorReporter = errorReporter;
        _appUpdater = appUpdater;
        _reportEmail = errorReporter.ReportEmail;
        _updateStatus = appUpdater.StatusText;
        appUpdater.StatusChanged += (_, _) =>
            MainThread.BeginInvokeOnMainThread(() => UpdateStatus = _appUpdater.StatusText);
    }

    [ObservableProperty]
    private bool _isAdvancedVisible;

    [ObservableProperty]
    private string _nominatimUrl = NavigationSettings.Servers.Nominatim;

    [ObservableProperty]
    private string _osrmUrl = NavigationSettings.Servers.Osrm;

    [ObservableProperty]
    private string _groupRelayUrl = GroupRideSettings.Address;

    private readonly IGroupRideService _groups;
    private readonly GroupRelayOptions _groupOptions;

    [ObservableProperty]
    private string _serverStatus = string.Empty;

    [RelayCommand]
    private void ToggleAdvanced() => IsAdvancedVisible = !IsAdvancedVisible;

    [RelayCommand]
    private async Task SaveServersAsync()
    {
        if (!NavigationServers.TryNormalize(NominatimUrl, NavigationServers.DefaultNominatim, out var nominatim)
            || !NavigationServers.TryNormalize(OsrmUrl, NavigationServers.DefaultOsrm, out var osrm)
            || !NavigationServers.TryNormalize(GroupRelayUrl, GroupRelayOptions.DefaultAddress, out var relay))
        {
            ServerStatus = "Adres https:// ile başlamalı. Kaydedilmedi.";
            return;
        }

        NavigationSettings.Servers = new NavigationServers(nominatim, osrm);
        (NominatimUrl, OsrmUrl) = (nominatim, osrm);
        // Adres değişirse eski sunucudaki gruptan ayrılınır; paylaşım sahipsiz kalmaz.
        if (relay != _groupOptions.Address)
        {
            await _groups.LeaveAsync();
            GroupRideSettings.Address = _groupOptions.Address = relay;
        }

        GroupRelayUrl = relay;
        ServerStatus = "Kaydedildi.";
    }

    [RelayCommand]
    private Task ResetServersAsync()
    {
        (NominatimUrl, OsrmUrl) = (NavigationServers.DefaultNominatim, NavigationServers.DefaultOsrm);
        GroupRelayUrl = GroupRelayOptions.DefaultAddress;
        return SaveServersAsync();
    }

    [RelayCommand]
    private Task EditDashboardAsync() => Shell.Current.GoToAsync(nameof(Views.DashboardCardsPage));

    [RelayCommand]
    private Task CheckUpdateAsync() => _appUpdater.CheckAsync(userInitiated: true);

    private readonly IBatteryOptimization _battery;

    // Sıra KeepScreenOnMode değerleriyle aynıdır.
    public IReadOnlyList<string> KeepScreenOnOptions { get; } = ["Kapalı", "Kayıt sürerken", "Gösterge açıkken"];

    [ObservableProperty]
    private int _keepScreenOnIndex = (int)KeepScreenOnSettings.Mode;

    partial void OnKeepScreenOnIndexChanged(int value)
    {
        // Picker yeniden bağlanırken -1 gönderebilir.
        if (value >= 0 && value < KeepScreenOnOptions.Count)
            KeepScreenOnSettings.Mode = (KeepScreenOnMode)value;
    }

    public bool IsBatterySupported => _battery.IsSupported;

    [ObservableProperty]
    private string _batteryStatus = string.Empty;

    [ObservableProperty]
    private bool _isBatteryRestricted;

    public void RefreshBatteryStatus()
    {
        if (!_battery.IsSupported)
            return;

        var exempt = _battery.IsExempt;
        IsBatteryRestricted = !exempt;
        BatteryStatus = BatteryRestriction.StatusText(exempt);
    }

    [RelayCommand]
    private void OpenBatterySettings()
    {
        if (!_battery.OpenSettings())
            BatteryStatus = "Pil ayarı sayfası açılamadı. Telefon ayarlarından pil bölümüne bakın.";
    }

    private const string VehicleModeKey = "vehicle_mode";

    [ObservableProperty]
    private int _vehicleModeIndex = Preferences.Default.Get(VehicleModeKey, (int)VehicleModes.Default);

    public bool IsWalk => VehicleModeIndex == (int)VehicleMode.Walk;
    public bool IsBicycle => VehicleModeIndex == (int)VehicleMode.Bicycle;
    public bool IsMotorcycle => VehicleModeIndex == (int)VehicleMode.Motorcycle;
    public bool IsCar => VehicleModeIndex == (int)VehicleMode.Car;

    partial void OnVehicleModeIndexChanged(int value)
    {
        Preferences.Default.Set(VehicleModeKey, value);
        OnPropertyChanged(nameof(IsWalk));
        OnPropertyChanged(nameof(IsBicycle));
        OnPropertyChanged(nameof(IsMotorcycle));
        OnPropertyChanged(nameof(IsCar));
    }

    [RelayCommand]
    private void SetVehicleMode(string index) => VehicleModeIndex = int.Parse(index);

    [ObservableProperty]
    private bool _speedAlertEnabled = SpeedAlertSettings.Enabled;

    [ObservableProperty]
    private int _speedAlertLimitIndex = LimitIndex();

    [ObservableProperty]
    private string _speechTestStatus = string.Empty;

    [ObservableProperty]
    private bool _routeVoiceEnabled = RouteVoiceSettings.Enabled;

    partial void OnRouteVoiceEnabledChanged(bool value) => RouteVoiceSettings.Enabled = value;

    public IReadOnlyList<int> SpeedAlertLimits => SpeedAlertOptions.Limits;

    private static int LimitIndex() =>
        (SpeedAlertSettings.LimitKmh - SpeedAlertOptions.MinLimitKmh) / SpeedAlertOptions.StepKmh;

    partial void OnSpeedAlertEnabledChanged(bool value) => SpeedAlertSettings.Enabled = value;

    partial void OnSpeedAlertLimitIndexChanged(int value)
    {
        if (value >= 0 && value < SpeedAlertLimits.Count)
            SpeedAlertSettings.LimitKmh = SpeedAlertLimits[value];
    }

    [RelayCommand]
    private async Task TestSpeechAsync()
    {
        SpeechTestStatus = string.Empty;
        // Örnek hız: sınırın bir adım üstü.
        var text = SpeedAlertOptions.SpokenText(SpeedAlertSettings.LimitKmh + SpeedAlertOptions.StepKmh);
        if (!await _speech.SpeakAsync(text))
            SpeechTestStatus = "Ses motoru bulunamadı. Telefona bir metin okuma (TTS) motoru kurun.";
    }

    partial void OnReportEmailChanged(string value) => _errorReporter.ReportEmail = value;

    [RelayCommand]
    private async Task SendReportAsync()
    {
        if (!await _errorReporter.SendAsync())
            CrashLogStatus = "Gönderilecek hata kaydı yok (ya da e-posta uygulaması bulunamadı)";
    }

    public string Title => "Ayarlar";

    public string AppVersionText { get; } = $"Sürüm {AppInfo.VersionString} (build {AppInfo.BuildString})";

    [RelayCommand]
    public async Task LoadAsync()
    {
        SpeedAlertEnabled = SpeedAlertSettings.Enabled;
        RouteVoiceEnabled = RouteVoiceSettings.Enabled;
        SpeedAlertLimitIndex = LimitIndex();
        KeepScreenOnIndex = (int)KeepScreenOnSettings.Mode;
        RefreshBatteryStatus();
        var text = await _crashLog.ReadAsync();
        CrashLogStatus = CrashLogStatusText.From(text is null ? null : Encoding.UTF8.GetByteCount(text));
        await RefreshMapCacheAsync();
    }

    private readonly IMapTileCache _tileCache;

    [ObservableProperty]
    private string _mapCacheStatus = MapCacheText.From(0);

    private async Task RefreshMapCacheAsync() =>
        MapCacheStatus = MapCacheText.From(await Task.Run(_tileCache.GetSizeBytes));

    [RelayCommand]
    private async Task ClearMapCacheAsync()
    {
        if (!await Shell.Current.CurrentPage.DisplayAlertAsync(
                "Harita önbelleği",
                "Kaydedilen harita görüntüleri silinecek; internet yokken harita görünmez. Sürüş kayıtları silinmez.",
                "Temizle",
                "Vazgeç"))
        {
            return;
        }

        await Task.Run(_tileCache.Clear);
        await RefreshMapCacheAsync();
    }

    [RelayCommand]
    private async Task ShareCrashLogAsync()
    {
        if (await _crashLog.ReadAsync() is null)
        {
            return;
        }

        await Share.Default.RequestAsync(new ShareFileRequest(
            "MYG RideR hata kaydı",
            new ShareFile(_crashLog.FilePath)));
    }

    [RelayCommand]
    private async Task ClearCrashLogAsync()
    {
        await _crashLog.ClearAsync();
        await LoadAsync();
    }
}
