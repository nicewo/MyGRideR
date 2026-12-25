using MYG.RideR.Application.Dashboard;
using MYG.RideR.Mobile.Services;
using MYG.RideR.Mobile.Views;

namespace MYG.RideR.Mobile.Controls;

public partial class BottomToolbar : ContentView
{
    public BottomToolbar()
    {
        InitializeComponent();
        RefreshAlertText();

        // Statik olaya yalnızca görünürken abone olunur; aksi halde denetim bellekte kalır.
        Loaded += (_, _) =>
        {
            SpeedAlertSettings.Changed -= RefreshAlertText;
            SpeedAlertSettings.Changed += RefreshAlertText;
            RefreshAlertText();
        };
        Unloaded += (_, _) => SpeedAlertSettings.Changed -= RefreshAlertText;
    }

    /// <summary>Yatay ekran için alçak çubuk; kayıt düğmesi eldivenle basılacak boyda kalır.</summary>
    public void SetCompact(bool compact)
    {
        Bar.Margin = compact ? new Thickness(12, 0, 12, 4) : new Thickness(12, 0, 12, 10);
        Bar.Padding = compact ? new Thickness(6, 0) : new Thickness(6, 4);
        RecordButton.HeightRequest = RecordButton.WidthRequest = compact ? 56 : 64;
        RecordButton.CornerRadius = compact ? 28 : 32;
    }

    private async void TripsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(TripsPage));

    private async void SettingsClicked(object? sender, EventArgs e) =>
        await Shell.Current.GoToAsync(nameof(SettingsPage));

    private void AlertClicked(object? sender, EventArgs e) =>
        SpeedAlertSettings.Enabled = !SpeedAlertSettings.Enabled;

    private void RefreshAlertText() =>
        AlertButton.Text = SpeedAlertOptions.ButtonText(SpeedAlertSettings.Enabled, SpeedAlertSettings.LimitKmh);
}
