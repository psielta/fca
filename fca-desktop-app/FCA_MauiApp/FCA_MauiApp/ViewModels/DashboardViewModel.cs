using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FCA_MauiApp.Services.Session;
using Serilog;

namespace FCA_MauiApp.ViewModels;

public partial class DashboardViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;

    [ObservableProperty]
    private AdminLayoutViewModel _adminLayoutViewModel;

    [ObservableProperty]
    private string _welcomeMessage = "Welcome!";

    [ObservableProperty]
    private string _organizationName = "N/A";

    public DashboardViewModel(ISessionService sessionService, AdminLayoutViewModel adminLayoutViewModel)
    {
        _sessionService = sessionService;
        _adminLayoutViewModel = adminLayoutViewModel;
        LoadDashboardData();
    }

    private void LoadDashboardData()
    {
        var session = _sessionService.CurrentSession;
        if (session != null)
        {
            var firstName = GetFirstName(session.FullName ?? session.Email ?? "User");
            WelcomeMessage = $"Welcome back, {firstName}!";
            OrganizationName = session.Tenant?.Name ?? "Personal";
        }
    }

    private static string GetFirstName(string fullName)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            return "User";

        var parts = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 0 ? parts[0] : fullName;
    }

    [RelayCommand]
    private async Task NavigateToProfileAsync()
    {
        try
        {
            await Shell.Current.GoToAsync("//admin/profile");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to navigate to profile");
        }
    }

    [RelayCommand]
    private async Task NavigateToSettingsAsync()
    {
        try
        {
            await Shell.Current.GoToAsync("//admin/settings");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to navigate to settings");
        }
    }

    public void RefreshData()
    {
        LoadDashboardData();
        AdminLayoutViewModel.RefreshUserInfo();
    }
}
