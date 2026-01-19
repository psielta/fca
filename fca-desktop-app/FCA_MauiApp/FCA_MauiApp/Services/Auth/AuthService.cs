using FCA_MauiApp.ApiClient;
using FCA_MauiApp.Services.Session;
using Serilog;

namespace FCA_MauiApp.Services.Auth;

/// <summary>
/// Handles authentication operations including login, register, and session management.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IClient _apiClient;
    private readonly ISessionService _sessionService;

    public AuthService(IClient apiClient, ISessionService sessionService)
    {
        _apiClient = apiClient;
        _sessionService = sessionService;
    }

    public bool IsAuthenticated => _sessionService.IsSessionValid();

    public async Task<AuthResult<AuthResponse>> LoginAsync(string email, string password)
    {
        try
        {
            var command = new LoginCommand
            {
                Email = email,
                Password = password
            };

            var response = await _apiClient.LoginAsync(command);

            await _sessionService.SaveSessionAsync(response);

            Log.Information("User {Email} logged in successfully", email);
            return AuthResult<AuthResponse>.Success(response);
        }
        catch (ApiException<ProblemDetails> ex)
        {
            var errorMessage = ex.Result?.Detail ?? ex.Result?.Title ?? "Login failed";
            Log.Warning("Login failed for {Email}: {Error}", email, errorMessage);
            return AuthResult<AuthResponse>.Failure(errorMessage);
        }
        catch (ApiException ex)
        {
            var errorMessage = ex.Message;
            if (ex.StatusCode == 401)
            {
                errorMessage = "Invalid email or password";
            }
            Log.Warning("Login failed for {Email}: {Error}", email, errorMessage);
            return AuthResult<AuthResponse>.Failure(errorMessage);
        }
        catch (HttpRequestException ex)
        {
            Log.Warning(ex, "Network error during login for {Email}", email);
            return AuthResult<AuthResponse>.Failure("Unable to connect to server. Please check your internet connection.", isOffline: true);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error during login for {Email}", email);
            return AuthResult<AuthResponse>.Failure("An unexpected error occurred");
        }
    }

    public async Task<AuthResult<AuthResponse>> RegisterAsync(string email, string password, string fullName, string? tenantName = null)
    {
        try
        {
            var command = new RegisterCommand
            {
                Email = email,
                Password = password,
                FullName = fullName,
                TenantName = tenantName
            };

            var response = await _apiClient.RegisterAsync(command);

            await _sessionService.SaveSessionAsync(response);

            Log.Information("User {Email} registered successfully", email);
            return AuthResult<AuthResponse>.Success(response);
        }
        catch (ApiException<ProblemDetails> ex)
        {
            var errorMessage = ex.Result?.Detail ?? ex.Result?.Title ?? "Registration failed";
            Log.Warning("Registration failed for {Email}: {Error}", email, errorMessage);
            return AuthResult<AuthResponse>.Failure(errorMessage);
        }
        catch (ApiException ex)
        {
            var errorMessage = ex.Message;
            if (ex.StatusCode == 400)
            {
                errorMessage = "Invalid registration data. Please check your input.";
            }
            else if (ex.StatusCode == 409)
            {
                errorMessage = "An account with this email already exists";
            }
            Log.Warning("Registration failed for {Email}: {Error}", email, errorMessage);
            return AuthResult<AuthResponse>.Failure(errorMessage);
        }
        catch (HttpRequestException ex)
        {
            Log.Warning(ex, "Network error during registration for {Email}", email);
            return AuthResult<AuthResponse>.Failure("Unable to connect to server. Please check your internet connection.", isOffline: true);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error during registration for {Email}", email);
            return AuthResult<AuthResponse>.Failure("An unexpected error occurred");
        }
    }

    public async Task LogoutAsync()
    {
        await _sessionService.ClearSessionAsync();
        Log.Information("User logged out");
    }

    public async Task<bool> TryRestoreSessionAsync()
    {
        try
        {
            await _sessionService.LoadSessionAsync();

            if (_sessionService.IsSessionValid())
            {
                Log.Information("Session restored successfully");
                return true;
            }

            Log.Information("No valid session found to restore");
            return false;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to restore session");
            return false;
        }
    }
}
