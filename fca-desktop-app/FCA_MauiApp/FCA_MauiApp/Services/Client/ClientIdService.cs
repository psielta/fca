using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FCA_MauiApp.Services.Client;

/// <summary>
/// Service for managing the unique client ID and local sequence numbers.
/// </summary>
public class ClientIdService : IClientIdService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly SemaphoreSlim _sequenceLock = new(1, 1);
    private Guid? _cachedClientId;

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
        return settings.ClientId;
    }

    public async Task<long> GetNextSequenceAsync()
    {
        await _sequenceLock.WaitAsync();
        try
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync();
            var settings = await db.ClientSettings.FirstOrDefaultAsync();

            if (settings == null)
            {
                // Ensure client settings exist
                await GetClientIdAsync();
                settings = await db.ClientSettings.FirstAsync();
            }

            settings.LastLocalSequence++;
            await db.SaveChangesAsync();

            return settings.LastLocalSequence;
        }
        finally
        {
            _sequenceLock.Release();
        }
    }
}
