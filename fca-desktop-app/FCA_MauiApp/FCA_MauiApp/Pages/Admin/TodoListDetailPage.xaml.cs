using FCA_MauiApp.ViewModels;

namespace FCA_MauiApp.Pages.Admin;

public partial class TodoListDetailPage : ContentPage
{
    public TodoListDetailPage(TodoListDetailViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is TodoListDetailViewModel vm)
        {
            vm.RefreshData();
        }
    }
}
