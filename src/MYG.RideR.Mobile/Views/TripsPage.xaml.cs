using MYG.RideR.Application.Trips;
using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class TripsPage : ContentPage
{
    public TripsPage(TripsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
    
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        try
        {
            await ((TripsViewModel)BindingContext).LoadAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }

    private async void OnTripMenuClicked(object? sender, EventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not TripListItem item)
            return;

        const string rename = "Yeniden adlandır";
        const string delete = "Sil";
        try
        {
            var choice = await DisplayActionSheetAsync(item.Title, "Vazgeç", null, rename, delete);
            if (choice == rename)
                await RenameAsync(item);
            else if (choice == delete)
                await DeleteAsync(item);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            await DisplayAlertAsync("Sürüş", "İşlem yapılamadı: " + ex.Message, "Tamam");
        }
    }

    private async Task RenameAsync(TripListItem item)
    {
        var name = await DisplayPromptAsync(
            "Yeniden adlandır", "Boş bırakılırsa tarih gösterilir.", "Kaydet", "Vazgeç",
            maxLength: TripNaming.MaxLength, initialValue: item.Name ?? string.Empty);

        // null means cancelled; an empty string clears the name.
        if (name is not null)
            await ((TripsViewModel)BindingContext).RenameAsync(item.Id, name);
    }

    private async Task DeleteAsync(TripListItem item)
    {
        var viewModel = (TripsViewModel)BindingContext;
        if (!viewModel.IsActive(item.Id))
        {
            if (!await DisplayAlertAsync("Sürüşü sil", item.DeleteConfirmation, "Sil", "Vazgeç"))
                return;

            if (await viewModel.DeleteAsync(item.Id))
                return;
        }

        await DisplayAlertAsync("Sürüşü sil", TripDeleter.ActiveTripMessage, "Tamam");
    }

    private async void OnTripTapped(object? sender, TappedEventArgs e)
    {
        if ((sender as BindableObject)?.BindingContext is not TripListItem item)
            return;

        try
        {
            await Shell.Current.GoToAsync($"tripdetail?id={item.Id}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
        }
    }
}
