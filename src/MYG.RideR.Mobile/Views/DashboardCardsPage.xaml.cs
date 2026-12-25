using MYG.RideR.Mobile.ViewModels;

namespace MYG.RideR.Mobile.Views;

public partial class DashboardCardsPage : ContentPage
{
    public DashboardCardsPage(DashboardCardsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }
}
