using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FCA_MauiApp.Services.Session;
using Serilog;

namespace FCA_MauiApp.ViewModels;

public partial class AdminLayoutViewModel : ObservableObject
{
    private readonly ISessionService _sessionService;

    [ObservableProperty]
    private string _userName = string.Empty;

    [ObservableProperty]
    private string _userInitials = string.Empty;

    [ObservableProperty]
    private string _currentRoute = "dashboard";

    public AdminLayoutViewModel(ISessionService sessionService)
    {
        _sessionService = sessionService;
        LoadUserInfo();
    }

    private void LoadUserInfo()
    {
        var session = _sessionService.CurrentSession;
        if (session != null)
        {
            UserName = session.FullName ?? session.Email ?? "User";
            UserInitials = GetInitials(UserName);
        }
        else
        {
            UserName = "User";
            UserInitials = "U";
        }
    }

    private static string GetInitials(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "U";

        var parts = name.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return "U";

        if (parts.Length == 1)
            return parts[0][0].ToString().ToUpper();

        return $"{parts[0][0]}{parts[^1][0]}".ToUpper();
    }

    [RelayCommand]
    private async Task NavigateAsync(string route)
    {
        CurrentRoute = route;

        try
        {
            await Shell.Current.GoToAsync($"//admin/{route}");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to navigate to {Route}", route);
        }
    }

    [RelayCommand]
    private async Task LogoutAsync()
    {
        try
        {
            await _sessionService.ClearSessionAsync();
            await Shell.Current.GoToAsync("//login");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to logout");
        }
    }

    public void RefreshUserInfo()
    {
        LoadUserInfo();
    }
}
