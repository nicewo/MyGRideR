using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class GroupRidePage : ContentPage
{
    private readonly GroupRideViewModel _viewModel;
    private IDispatcherTimer? _ageTimer;
    private Window? _window;

    public GroupRidePage(GroupRideViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        WatchWindow(Window);
        Resume();
    }

    protected override void OnDisappearing()
    {
        WatchWindow(null);
        base.OnDisappearing();
        Pause();
    }

    // OnDisappearing does not run when the app goes to the background; without this the page
    // would keep its hold on the location with the screen off.
    private void WatchWindow(Window? window)
    {
        if (_window is not null)
        {
            _window.Stopped -= Window_Stopped;
            _window.Resumed -= Window_Resumed;
        }

        _window = window;
        if (_window is not null)
        {
            _window.Stopped += Window_Stopped;
            _window.Resumed += Window_Resumed;
        }
    }

    private void Window_Stopped(object? sender, EventArgs e) => Pause();

    private void Window_Resumed(object? sender, EventArgs e) => Resume();

    private void Resume()
    {
        _viewModel.Start();

        // Konum yaşı ve uzaklık, röleden mesaj gelmese de ilerler.
        if (_ageTimer is null)
        {
            _ageTimer = Dispatcher.CreateTimer();
            _ageTimer.Interval = TimeSpan.FromSeconds(2);
            _ageTimer.Tick += (_, _) => _viewModel.Refresh();
        }

        _ageTimer.Start();
    }

    private async void Pause()
    {
        _ageTimer?.Stop();

        try
        {
            await _viewModel.StopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Group page location release failed: {ex.GetType().Name}");
        }
    }
}
