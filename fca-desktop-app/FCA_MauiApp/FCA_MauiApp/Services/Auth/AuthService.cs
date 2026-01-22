using FCA_MauiApp.ApiClient;
using FCA_MauiApp.Services.Session;
using FCA_MauiApp.Services.Sync;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace FCA_MauiApp.Services.Auth;

/// <summary>
/// Handles authentication operations including login, register, and session management.
/// </summary>
public class AuthService : IAuthService
{
    private readonly IClient _apiClient;
    private readonly ISessionService _sessionService;
    private readonly IServiceProvider _serviceProvider;

    public AuthService(IClient apiClient, ISessionService sessionService, IServiceProvider serviceProvider)
    {
        _apiClient = apiClient;
        _sessionService = sessionService;
        _serviceProvider = serviceProvider;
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

            // Fetch user info to get UserId
            await FetchAndUpdateUserIdAsync();

            Log.Information("User {Email} logged in successfully", email);

            // Perform initial sync after successful login
            await PerformInitialSyncAsync();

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

            // Fetch user info to get UserId
            await FetchAndUpdateUserIdAsync();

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

                // Fetch UserId if missing
                if (string.IsNullOrEmpty(_sessionService.CurrentSession?.UserId))
                {
                    await FetchAndUpdateUserIdAsync();
                }

                // Perform initial sync to ensure local database is populated
                await PerformInitialSyncAsync();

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

    /// <summary>
    /// Fetches user info from /me endpoint and updates the session with UserId.
    /// </summary>
    private async Task FetchAndUpdateUserIdAsync()
    {
        try
        {
            var userInfo = await _apiClient.MeAsync();

            if (!string.IsNullOrEmpty(userInfo.UserId))
            {
                await _sessionService.UpdateUserIdAsync(userInfo.UserId);
            }
            else
            {
                Log.Warning("UserId not returned from /me endpoint");
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to fetch user info from /me endpoint");
            // Don't fail login - UserId is important but not blocking
        }
    }

    /// <summary>
    /// Performs initial synchronization of todos from REST API to local database.
    /// This ensures data is available even if Kafka offsets were committed before database deletion.
    /// </summary>
    private async Task PerformInitialSyncAsync()
    {
        try
        {
            // Create a scope since ITodoInitialSyncService is scoped
            using var scope = _serviceProvider.CreateScope();
            var syncService = scope.ServiceProvider.GetRequiredService<ITodoInitialSyncService>();

            var result = await syncService.SyncAllAsync();

            if (!result.Success)
            {
                Log.Warning("Initial sync failed: {Error}", result.ErrorMessage);
                // Don't fail login/restore - Kafka will eventually bring data
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Initial sync failed, continuing with login");
            // Don't fail login/restore - this is best-effort
        }
    }
}
