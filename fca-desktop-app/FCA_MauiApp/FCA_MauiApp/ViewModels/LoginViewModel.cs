using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FCA_MauiApp.Services.Auth;
using FCA_MauiApp.Validators;
using FluentValidation;
using Serilog;

namespace FCA_MauiApp.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IValidator<LoginModel> _validator;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _hasError;

    public LoginViewModel(IAuthService authService, IValidator<LoginModel> validator)
    {
        _authService = authService;
        _validator = validator;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = null;
        HasError = false;

        // Validate input
        var model = new LoginModel { Email = Email, Password = Password };
        var validationResult = await _validator.ValidateAsync(model);

        if (!validationResult.IsValid)
        {
            ErrorMessage = validationResult.Errors.First().ErrorMessage;
            HasError = true;
            return;
        }

        IsLoading = true;

        try
        {
            var result = await _authService.LoginAsync(Email, Password);

            if (result.IsSuccess)
            {
                // Navigate to admin dashboard
                await Shell.Current.GoToAsync("//admin/dashboard");
            }
            else
            {
                ErrorMessage = result.ErrorMessage;
                HasError = true;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error during login");
            ErrorMessage = "An unexpected error occurred";
            HasError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task GoToRegisterAsync()
    {
        await Shell.Current.GoToAsync("register");
    }

    partial void OnEmailChanged(string value)
    {
        // Clear error when user starts typing
        if (HasError)
        {
            HasError = false;
            ErrorMessage = null;
        }
    }

    partial void OnPasswordChanged(string value)
    {
        // Clear error when user starts typing
        if (HasError)
        {
            HasError = false;
            ErrorMessage = null;
        }
    }
}
