using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FCA_MauiApp.Services.Client;

/// <summary>
/// Service for managing the unique client ID and local sequence numbers.
/// Uses semaphores to prevent SQLite locking issues during concurrent access.
/// </summary>
public class ClientIdService : IClientIdService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private Guid? _cachedClientId;
    private long _cachedLastSequence;
    private bool _isInitialized;

    public ClientIdService(IDbContextFactory<AppDbContext> dbContextFactory)
    {
        _dbContextFactory = dbContextFactory;
    }

    public async Task<Guid> GetClientIdAsync()
    {
        if (_cachedClientId.HasValue)
        {
            return _cachedClientId.Value;
        }

        await _initLock.WaitAsync();
        try
        {
            // Double-check after acquiring lock
            if (_cachedClientId.HasValue)
            {
                return _cachedClientId.Value;
            }

            await using var db = await _dbContextFactory.CreateDbContextAsync();
            var settings = await db.ClientSettings.FirstOrDefaultAsync();

            if (settings == null)
            {
                settings = new ClientSettings
                {
                    Id = 1,
                    ClientId = Guid.NewGuid(),
                    LastLocalSequence = 0,
                    CreatedAt = DateTime.UtcNow
                };

                db.ClientSettings.Add(settings);
                await db.SaveChangesAsync();

                Log.Information("Created new client ID: {ClientId}", settings.ClientId);
            }

            _cachedClientId = settings.ClientId;
            _cachedLastSequence = settings.LastLocalSequence;
            _isInitialized = true;
            return settings.ClientId;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task<long> GetNextSequenceAsync()
    {
        // Ensure initialization has happened
        if (!_isInitialized)
        {
            await GetClientIdAsync();
        }

        // Use thread-safe increment in memory
        // Sequence is persisted at app shutdown or periodically, not on every increment
        // This avoids SQLite locking issues from concurrent database access
        var newSequence = Interlocked.Increment(ref _cachedLastSequence);

        return newSequence;
    }

    /// <summary>
    /// Persists the current sequence to the database. Call this at app shutdown.
    /// </summary>
    public async Task PersistSequenceAsync()
    {
        if (!_isInitialized)
        {
            return;
        }

        try
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();
            var settings = await db.ClientSettings.FirstOrDefaultAsync();
            if (settings != null)
            {
                settings.LastLocalSequence = _cachedLastSequence;
                await db.SaveChangesAsync();
                Log.Information("Persisted sequence {Sequence} to database", _cachedLastSequence);
            }
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Failed to persist sequence {Sequence} to database", _cachedLastSequence);
        }
    }

    /// <summary>
    /// Ensures client ID and sequence are initialized. Call this at app startup.
    /// </summary>
    public async Task InitializeAsync()
    {
        await GetClientIdAsync();
        Log.Information("ClientIdService initialized with ClientId: {ClientId}, LastSequence: {Sequence}",
            _cachedClientId, _cachedLastSequence);
    }
}
