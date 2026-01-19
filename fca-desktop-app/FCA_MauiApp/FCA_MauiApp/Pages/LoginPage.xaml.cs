using FCA_MauiApp.ViewModels;

namespace FCA_MauiApp.Pages;

public partial class LoginPage : ContentPage
{
    public LoginPage() : this(GetViewModel())
    {
    }

    public LoginPage(LoginViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private static LoginViewModel GetViewModel()
    {
        return Application.Current?.Handler?.MauiContext?.Services.GetService<LoginViewModel>()
            ?? throw new InvalidOperationException("Unable to resolve LoginViewModel from DI container");
    }
}
