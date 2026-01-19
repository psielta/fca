using FCA_MauiApp.ApiClient;

namespace FCA_MauiApp.Services.Auth;

/// <summary>
/// Result type for authentication operations.
/// </summary>
/// <typeparam name="T">The type of the result value.</typeparam>
public class AuthResult<T>
{
    public bool IsSuccess { get; init; }
    public T? Value { get; init; }
    public string? ErrorMessage { get; init; }
    public bool IsOffline { get; init; }

    public static AuthResult<T> Success(T value) => new() { IsSuccess = true, Value = value };
    public static AuthResult<T> Failure(string error, bool isOffline = false) => new() { IsSuccess = false, ErrorMessage = error, IsOffline = isOffline };
}

/// <summary>
/// Interface for authentication operations.
/// </summary>
public interface IAuthService
{
    /// <summary>
    /// Authenticates a user with email and password.
    /// </summary>
    Task<AuthResult<AuthResponse>> LoginAsync(string email, string password);

    /// <summary>
    /// Registers a new user.
    /// </summary>
    Task<AuthResult<AuthResponse>> RegisterAsync(string email, string password, string fullName, string? tenantName = null);

    /// <summary>
    /// Logs out the current user and clears the session.
    /// </summary>
    Task LogoutAsync();

    /// <summary>
    /// Attempts to restore a session from the local database.
    /// Returns true if a valid session was restored.
    /// </summary>
    Task<bool> TryRestoreSessionAsync();

    /// <summary>
    /// Checks if the user is currently authenticated.
    /// </summary>
    bool IsAuthenticated { get; }
}
