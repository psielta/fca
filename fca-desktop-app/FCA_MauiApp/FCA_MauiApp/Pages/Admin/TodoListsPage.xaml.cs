using FCA_MauiApp.ViewModels;

namespace FCA_MauiApp.Pages.Admin;

public partial class TodoListsPage : ContentPage
{
    public TodoListsPage(TodoListsViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (BindingContext is TodoListsViewModel vm)
        {
            vm.RefreshData();
        }
    }
}
