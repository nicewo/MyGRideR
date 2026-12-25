using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class SettingsPage : ContentPage
{
    public SettingsPage(SettingsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private Window? _window;

    // Sistemin pil ayarından dönüşte OnAppearing çalışmaz.
    private void Window_Resumed(object? sender, EventArgs e) =>
        ((SettingsViewModel)BindingContext).RefreshBatteryStatus();

    protected override void OnDisappearing()
    {
        if (_window is not null)
            _window.Resumed -= Window_Resumed;
        _window = null;
        base.OnDisappearing();
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        if (_window is not null)
            _window.Resumed -= Window_Resumed;
        _window = Window;
        if (_window is not null)
            _window.Resumed += Window_Resumed;

        try
        {
            await ((SettingsViewModel)BindingContext).LoadAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
