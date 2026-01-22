using FCA_MauiApp.ApiClient;
using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FCA_MauiApp.Services.Session;

/// <summary>
/// Manages user session persistence and retrieval from SQLite database.
/// Provides in-memory caching for quick access to current session.
/// </summary>
public class SessionService : ISessionService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private UserSession? _cachedSession;
    private readonly object _lock = new();

    public SessionService(IDbContextFactory<AppDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public UserSession? CurrentSession
    {
        get
        {
            lock (_lock)
            {
                return _cachedSession;
            }
        }
    }

    public async Task LoadSessionAsync()
    {
        try
        {
            await using var dbContext = await _dbContextFactory.CreateDbContextAsync();
            var session = await dbContext.UserSessions
                .Include(s => s.Tenant)
                .Include(s => s.Roles)
                .Include(s => s.Permissions)
                .FirstOrDefaultAsync(s => s.IsActive);

            lock (_lock)
            {
                _cachedSession = session;
            }

            if (session != null)
            {
                Log.Information("Session loaded for user {Email}", session.Email);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to load session from database");
        }
    }

    public async Task<UserSession?> GetCurrentSessionAsync()
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();
        return await dbContext.UserSessions
            .Include(s => s.Tenant)
            .Include(s => s.Roles)
            .Include(s => s.Permissions)
            .FirstOrDefaultAsync(s => s.IsActive);
    }

    public async Task SaveSessionAsync(AuthResponse authResponse)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

        // Deactivate existing sessions
        var existingSessions = await dbContext.UserSessions
            .Where(s => s.IsActive)
            .ToListAsync();

        foreach (var session in existingSessions)
        {
            session.IsActive = false;
        }

        // Create or update tenant data
        TenantData? tenantData = null;
        if (authResponse.Tenant != null && authResponse.Tenant.Id.HasValue)
        {
            var tenantId = authResponse.Tenant.Id.Value;
            tenantData = await dbContext.Tenants
                .FirstOrDefaultAsync(t => t.TenantId == tenantId);

            if (tenantData == null)
            {
                tenantData = new TenantData
                {
                    TenantId = tenantId,
                    Name = authResponse.Tenant.Name ?? string.Empty,
                    Slug = authResponse.Tenant.Slug ?? string.Empty
                };
                dbContext.Tenants.Add(tenantData);
            }
            else
            {
                tenantData.Name = authResponse.Tenant.Name ?? string.Empty;
                tenantData.Slug = authResponse.Tenant.Slug ?? string.Empty;
            }
        }

        // Create new session
        var newSession = new UserSession
        {
            UserId = string.Empty, // Will be populated if we call /me endpoint
            Email = authResponse.Email ?? string.Empty,
            FullName = authResponse.FullName ?? string.Empty,
            Token = authResponse.Token ?? string.Empty,
            TokenType = authResponse.TokenType ?? "Bearer",
            ExpiresAt = authResponse.ExpiresAt ?? DateTimeOffset.UtcNow.AddHours(1),
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow,
            Tenant = tenantData
        };

        // Add roles
        if (authResponse.Roles != null)
        {
            foreach (var role in authResponse.Roles)
            {
                newSession.Roles.Add(new UserRole { RoleName = role });
            }
        }

        // Add permissions
        if (authResponse.Permissions != null)
        {
            foreach (var permission in authResponse.Permissions)
            {
                newSession.Permissions.Add(new UserPermission { PermissionKey = permission });
            }
        }

        dbContext.UserSessions.Add(newSession);
        await dbContext.SaveChangesAsync();

        // Update cache
        lock (_lock)
        {
            _cachedSession = newSession;
        }

        Log.Information("Session saved for user {Email}", authResponse.Email);
    }

    public async Task ClearSessionAsync()
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

        var activeSessions = await dbContext.UserSessions
            .Where(s => s.IsActive)
            .ToListAsync();

        foreach (var session in activeSessions)
        {
            session.IsActive = false;
        }

        await dbContext.SaveChangesAsync();

        lock (_lock)
        {
            _cachedSession = null;
        }

        Log.Information("Session cleared");
    }

    public bool IsSessionValid()
    {
        lock (_lock)
        {
            if (_cachedSession == null)
                return false;

            return _cachedSession.IsActive && _cachedSession.ExpiresAt > DateTimeOffset.UtcNow;
        }
    }

    public string? GetToken()
    {
        lock (_lock)
        {
            return _cachedSession?.Token;
        }
    }

    public bool HasPermission(string permission)
    {
        lock (_lock)
        {
            if (_cachedSession == null)
                return false;

            return _cachedSession.Permissions.Any(p =>
                p.PermissionKey.Equals(permission, StringComparison.OrdinalIgnoreCase));
        }
    }

    public bool HasRole(string role)
    {
        lock (_lock)
        {
            if (_cachedSession == null)
                return false;

            return _cachedSession.Roles.Any(r =>
                r.RoleName.Equals(role, StringComparison.OrdinalIgnoreCase));
        }
    }

    public async Task UpdateUserIdAsync(string userId)
    {
        await using var dbContext = await _dbContextFactory.CreateDbContextAsync();

        var activeSession = await dbContext.UserSessions
            .FirstOrDefaultAsync(s => s.IsActive);

        if (activeSession != null)
        {
            activeSession.UserId = userId;
            await dbContext.SaveChangesAsync();

            // Update cache
            lock (_lock)
            {
                if (_cachedSession != null)
                {
                    _cachedSession.UserId = userId;
                }
            }

            Log.Information("Updated UserId for session: {UserId}", userId);
        }
    }
}
