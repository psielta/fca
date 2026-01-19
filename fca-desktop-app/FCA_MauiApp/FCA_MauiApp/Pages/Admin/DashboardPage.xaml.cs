using FCA_MauiApp.ViewModels;

namespace FCA_MauiApp.Pages.Admin;

public partial class DashboardPage : ContentPage
{
    public DashboardPage(DashboardViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is DashboardViewModel vm)
        {
            vm.RefreshData();
        }
    }
}
