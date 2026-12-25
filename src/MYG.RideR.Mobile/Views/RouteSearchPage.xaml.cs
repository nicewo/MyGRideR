using MYG.RideR.Application.Navigation;
using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class RouteSearchPage : ContentPage
{
    private readonly RouteSearchViewModel _viewModel;

    public RouteSearchPage(RouteSearchViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = _viewModel = viewModel;
    }

    private void SearchClicked(object? sender, EventArgs e)
    {
        QueryEntry.Unfocus();
        _viewModel.SearchCommand.Execute(null);
    }

    private async void ResultSelected(object? sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is not PlaceResult place)
            return;

        // Aynı sonuç hata sonrası yeniden seçilebilsin.
        ((CollectionView)sender!).SelectedItem = null;
        await _viewModel.SelectAsync(place);
    }

    protected override void OnDisappearing()
    {
        _viewModel.Cancel();
        base.OnDisappearing();
    }
}
