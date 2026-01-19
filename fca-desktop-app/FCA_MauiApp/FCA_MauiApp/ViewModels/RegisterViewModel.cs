using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FCA_MauiApp.Services.Auth;
using FCA_MauiApp.Validators;
using FluentValidation;
using Serilog;

namespace FCA_MauiApp.ViewModels;

public partial class RegisterViewModel : ObservableObject
{
    private readonly IAuthService _authService;
    private readonly IValidator<RegisterModel> _validator;

    [ObservableProperty]
    private string _email = string.Empty;

    [ObservableProperty]
    private string _password = string.Empty;

    [ObservableProperty]
    private string _confirmPassword = string.Empty;

    [ObservableProperty]
    private string _fullName = string.Empty;

    [ObservableProperty]
    private string? _tenantName;

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _hasError;

    public RegisterViewModel(IAuthService authService, IValidator<RegisterModel> validator)
    {
        _authService = authService;
        _validator = validator;
    }

    [RelayCommand]
    private async Task RegisterAsync()
    {
        ErrorMessage = null;
        HasError = false;

        // Validate input
        var model = new RegisterModel
        {
            Email = Email,
            Password = Password,
            ConfirmPassword = ConfirmPassword,
            FullName = FullName,
            TenantName = TenantName
        };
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
            var result = await _authService.RegisterAsync(
                Email,
                Password,
                FullName,
                string.IsNullOrWhiteSpace(TenantName) ? null : TenantName);

            if (result.IsSuccess)
            {
                // Navigate to main page
                await Shell.Current.GoToAsync("//main");
            }
            else
            {
                ErrorMessage = result.ErrorMessage;
                HasError = true;
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error during registration");
            ErrorMessage = "An unexpected error occurred";
            HasError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task GoToLoginAsync()
    {
        await Shell.Current.GoToAsync("..");
    }

    partial void OnEmailChanged(string value) => ClearError();
    partial void OnPasswordChanged(string value) => ClearError();
    partial void OnConfirmPasswordChanged(string value) => ClearError();
    partial void OnFullNameChanged(string value) => ClearError();
    partial void OnTenantNameChanged(string? value) => ClearError();

    private void ClearError()
    {
        if (HasError)
        {
            HasError = false;
            ErrorMessage = null;
        }
    }
}
