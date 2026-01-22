using FCA_MauiApp.ApiClient;
using FCA_MauiApp.Models.Entities;

namespace FCA_MauiApp.Services.Session;

/// <summary>
/// Interface for managing user session persistence and retrieval.
/// </summary>
public interface ISessionService
{
    /// <summary>
    /// Gets the current active session from the database.
    /// </summary>
    Task<UserSession?> GetCurrentSessionAsync();

    /// <summary>
    /// Saves the authentication response as a new session.
    /// Deactivates any existing sessions.
    /// </summary>
    Task SaveSessionAsync(AuthResponse authResponse);

    /// <summary>
    /// Clears the current session (logout).
    /// </summary>
    Task ClearSessionAsync();

    /// <summary>
    /// Checks if the current session is still valid (not expired).
    /// </summary>
    bool IsSessionValid();

    /// <summary>
    /// Gets the current session's token.
    /// </summary>
    string? GetToken();

    /// <summary>
    /// Checks if the current user has a specific permission.
    /// </summary>
    bool HasPermission(string permission);

    /// <summary>
    /// Checks if the current user has a specific role.
    /// </summary>
    bool HasRole(string role);

    /// <summary>
    /// Loads the session from database into memory cache.
    /// Called at app startup.
    /// </summary>
    Task LoadSessionAsync();

    /// <summary>
    /// Gets the cached current session (without database access).
    /// </summary>
    UserSession? CurrentSession { get; }

    /// <summary>
    /// Updates the UserId for the current active session.
    /// Called after fetching user info from /me endpoint.
    /// </summary>
    Task UpdateUserIdAsync(string userId);
}
