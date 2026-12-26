using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MYG.RideR.Application.Abstractions;
using MYG.RideR.Application.Groups;
using MYG.RideR.Core.Domain;
using MYG.RideR.Mobile.Services;

namespace MYG.RideR.Mobile.ViewModels;

public sealed partial class GroupColorOption(int index, Color color) : ObservableObject
{
    public int Index { get; } = index;
    public Color Color { get; } = color;
    public string Description => $"Renk {Index + 1}";

    [ObservableProperty]
    private bool _isSelected;
}

public sealed record GroupMemberItem(GroupMemberRow Row, Color Color)
{
    public double Opacity => Row.IsFaded ? 0.5 : 1;
}

public sealed partial class GroupRideViewModel : ObservableObject
{
    private readonly IGroupRideService _groups;
    private readonly ILiveLocationFeed _feed;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _locationGate = new(1, 1);
    private GroupProblem _actionProblem;
    private bool _visible;
    private bool _locationTried;
    private bool _locationHeld;

    public GroupRideViewModel(IGroupRideService groups, ILiveLocationFeed feed, TimeProvider time)
    {
        _groups = groups;
        _feed = feed;
        _time = time;

        Colors = Enumerable.Range(0, GroupLimits.ColorCount)
            .Select(i => new GroupColorOption(i, ColorFor(i)))
            .ToArray();
        SelectColor(Colors[Math.Clamp(GroupRideSettings.Color, 0, GroupLimits.ColorCount - 1)]);
        _nickname = GroupRideSettings.Nickname;
        _screen = Build();
    }

    public IReadOnlyList<GroupColorOption> Colors { get; }

    public ObservableCollection<GroupMemberItem> Members { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(
        nameof(IsSetup), nameof(IsConnecting), nameof(IsInGroup), nameof(HasMessage), nameof(HasNoMembers))]
    private GroupScreen _screen;

    [ObservableProperty]
    private string _nickname;

    [ObservableProperty]
    private string _joinCode = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    private bool _isBusy;

    public bool IsIdle => !IsBusy;
    public bool IsSetup => Screen.Mode == GroupScreenMode.Setup;
    public bool IsConnecting => Screen.Mode == GroupScreenMode.Connecting;
    public bool IsInGroup => Screen.Mode == GroupScreenMode.InGroup;
    public bool HasMessage => Screen.Message.Length > 0;
    public bool HasNoMembers => Screen.Members.Count == 0;

    // Yapıştırılan paylaşım metninden yalnız kod kalır.
    partial void OnJoinCodeChanged(string value)
    {
        if (GroupScreen.TryExtractCode(value, out var code) && value != GroupCode.Format(code))
            JoinCode = GroupCode.Format(code);
    }

    public void Start()
    {
        _visible = true;
        _locationTried = false;
        _groups.Changed -= Groups_Changed;
        _groups.Changed += Groups_Changed;
        Refresh();
    }

    public Task StopAsync()
    {
        _visible = false;
        _groups.Changed -= Groups_Changed;
        return SyncLocationAsync();
    }

    public void Refresh()
    {
        Screen = Build();
        UpdateMembers();
        _ = SyncLocationAsync();
    }

    private void Groups_Changed() => MainThread.BeginInvokeOnMainThread(Refresh);

    private GroupScreen Build() => GroupScreen.From(
        _groups.Current, _actionProblem, _feed.LatestSample, _time.GetUtcNow(), _time.LocalTimeZone);

    // Satırlar yerinde güncellenir; liste her saniye yeniden kurulmaz.
    private void UpdateMembers()
    {
        var rows = Screen.Members;
        for (var i = 0; i < rows.Count; i++)
        {
            var item = new GroupMemberItem(rows[i], ColorFor(rows[i].Color));
            if (i == Members.Count)
                Members.Add(item);
            else if (Members[i].Row != rows[i])
                Members[i] = item;
        }

        while (Members.Count > rows.Count)
            Members.RemoveAt(Members.Count - 1);
    }

    // Uzaklık için kendi konumu gerekir: sayfa açık ve gruptayken aynı canlı akış tutulur.
    private async Task SyncLocationAsync()
    {
        await _locationGate.WaitAsync();
        try
        {
            var wanted = _visible && IsInGroup;
            if (wanted && !_locationHeld && !_locationTried)
            {
                _locationTried = true;
                _locationHeld = await _feed.AcquireAsync();
            }
            else if (!wanted && _locationHeld)
            {
                _locationHeld = false;
                _locationTried = false;
                await _feed.ReleaseAsync();
            }
        }
        catch (Exception)
        {
            // Konum yoksa yalnız uzaklık boş kalır.
        }
        finally
        {
            _locationGate.Release();
        }
    }

    [RelayCommand]
    private void SelectColor(GroupColorOption option)
    {
        foreach (var color in Colors)
            color.IsSelected = color == option;
    }

    [RelayCommand]
    private Task CreateAsync() => EnterAsync((name, color) => _groups.CreateAsync(name, color));

    [RelayCommand]
    private Task JoinAsync() => EnterAsync((name, color) => _groups.JoinAsync(JoinCode, name, color));

    private Task EnterAsync(Func<string, int, Task<GroupProblem>> enter) => RunAsync(async () =>
    {
        var name = Nickname.Trim();
        var color = Colors.First(c => c.IsSelected).Index;
        GroupRideSettings.Nickname = name;
        GroupRideSettings.Color = color;

        var problem = await enter(name, color);
        if (problem == GroupProblem.None)
            JoinCode = string.Empty;
        return problem;
    });

    // Bağlanırken vazgeçmek için de kullanılır; bu yüzden IsBusy beklenmez.
    [RelayCommand]
    private async Task CancelAsync()
    {
        _actionProblem = GroupProblem.None;
        await _groups.LeaveAsync();
        Refresh();
    }

    [RelayCommand]
    private async Task LeaveAsync()
    {
        if (!await Shell.Current.CurrentPage.DisplayAlertAsync(
                "Gruptan ayrıl", "Gruptan ayrılacaksın; konum paylaşımı da durur.", "Ayrıl", "Vazgeç"))
        {
            return;
        }

        await CancelAsync();
    }

    [RelayCommand]
    private Task StartSharingAsync() => RunAsync(async () =>
    {
        if (!GroupRideSettings.SharingConsentGiven)
        {
            if (!await Shell.Current.CurrentPage.DisplayAlertAsync(
                    GroupScreen.ConsentTitle, GroupScreen.ConsentText, "Paylaşımı başlat", "Vazgeç"))
            {
                return GroupProblem.None;
            }

            GroupRideSettings.SharingConsentGiven = true;
        }

        return await _groups.StartSharingAsync();
    });

    [RelayCommand]
    private Task StopSharingAsync() => RunAsync(async () =>
    {
        await _groups.StopSharingAsync();
        return GroupProblem.None;
    });

    [RelayCommand]
    private Task ShareCodeAsync() => _groups.Current.Code is { } code
        ? Share.Default.RequestAsync(new ShareTextRequest(GroupScreen.ShareText(code), "Grup kodu"))
        : Task.CompletedTask;

    private async Task RunAsync(Func<Task<GroupProblem>> action)
    {
        if (IsBusy)
            return;

        IsBusy = true;
        _actionProblem = GroupProblem.None;
        Refresh();
        try
        {
            _actionProblem = await action();
        }
        finally
        {
            IsBusy = false;
            Refresh();
        }
    }

    private static Color ColorFor(int index) =>
        Microsoft.Maui.Controls.Application.Current!.Resources.TryGetValue($"GroupRider{index}", out var value)
        && value is Color color
            ? color
            : Microsoft.Maui.Graphics.Colors.Gray;
}
