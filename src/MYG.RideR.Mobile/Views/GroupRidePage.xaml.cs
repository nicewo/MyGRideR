using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class GroupRidePage : ContentPage
{
    private readonly GroupRideViewModel _viewModel;
    private IDispatcherTimer? _ageTimer;

    public GroupRidePage(GroupRideViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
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

    protected override async void OnDisappearing()
    {
        _ageTimer?.Stop();
        base.OnDisappearing();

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
