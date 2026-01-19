using FCA_MauiApp.ViewModels;

namespace FCA_MauiApp.Pages;

public partial class RegisterPage : ContentPage
{
    public RegisterPage() : this(GetViewModel())
    {
    }

    public RegisterPage(RegisterViewModel viewModel)
    {
        InitializeComponent();
        BindingContext = viewModel;
    }

    private static RegisterViewModel GetViewModel()
    {
        return Application.Current?.Handler?.MauiContext?.Services.GetService<RegisterViewModel>()
            ?? throw new InvalidOperationException("Unable to resolve RegisterViewModel from DI container");
    }
}
