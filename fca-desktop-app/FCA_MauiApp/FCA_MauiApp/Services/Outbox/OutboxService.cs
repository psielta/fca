using System.Text.Json;
using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using FCA_MauiApp.Services.Client;
using FCA_MauiApp.Services.Session;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FCA_MauiApp.Services.Outbox;

/// <summary>
/// Service for managing outbox events.
/// </summary>
public class OutboxService : IOutboxService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly IClientIdService _clientIdService;
    private readonly ISessionService _sessionService;

    public OutboxService(
        IDbContextFactory<AppDbContext> dbContextFactory,
        IClientIdService clientIdService,
        ISessionService sessionService)
    {
        _dbContextFactory = dbContextFactory;
        _clientIdService = clientIdService;
        _sessionService = sessionService;
    }

    public async Task<OutboxEvent> AddEventAsync<TPayload>(
        AppDbContext db,
        Guid entityId,
        string eventType,
        TPayload payload)
    {
        var session = _sessionService.CurrentSession;
        if (session?.Tenant == null)
        {
            throw new InvalidOperationException("No active session with tenant. Cannot create outbox event.");
        }

        var clientId = await _clientIdService.GetClientIdAsync();
        var localSequence = await _clientIdService.GetNextSequenceAsync();

        var outboxEvent = new OutboxEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = entityId,
            EventType = eventType,
            UserId = session.UserId,
            TenantId = session.Tenant.TenantId,
            ClientId = clientId,
            LocalSequence = localSequence,
            ClientTimestamp = DateTime.UtcNow,
            Payload = JsonSerializer.Serialize(payload),
            CreatedAt = DateTime.UtcNow,
            PublishedAt = null,
            RetryCount = 0,
            LastError = null
        };

        db.OutboxEvents.Add(outboxEvent);

        Log.Debug(
            "Added outbox event: {EventType} for entity {EntityId}, sequence {Sequence}",
            eventType, entityId, localSequence);

        return outboxEvent;
    }

    public async Task<List<OutboxEvent>> GetPendingEventsAsync(int limit = 100)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync();
        return await db.OutboxEvents
            .Where(e => e.PublishedAt == null)
            .OrderBy(e => e.LocalSequence)
            .Take(limit)
            .ToListAsync();
    }

    public async Task MarkAsPublishedAsync(Guid eventId)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync();
        var evt = await db.OutboxEvents.FindAsync(eventId);
        if (evt != null)
        {
            evt.PublishedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();

            Log.Debug(
                "Marked event {EventId} as published at {PublishedAt}",
                eventId, evt.PublishedAt);
        }
    }

    public async Task MarkAsFailedAsync(Guid eventId, string error)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync();
        var evt = await db.OutboxEvents.FindAsync(eventId);
        if (evt != null)
        {
            evt.RetryCount++;
            evt.LastError = error?.Length > 1000 ? error[..1000] : error;
            await db.SaveChangesAsync();

            Log.Warning(
                "Event {EventId} failed (attempt {RetryCount}): {Error}",
                eventId, evt.RetryCount, error);
        }
    }

    public async Task<int> GetPendingCountAsync()
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync();
        return await db.OutboxEvents.CountAsync(e => e.PublishedAt == null);
    }

    public async Task<int> CleanupOldEventsAsync(DateTime olderThan)
    {
        await using var db = await _dbContextFactory.CreateDbContextAsync();
        var oldEvents = await db.OutboxEvents
            .Where(e => e.PublishedAt != null && e.PublishedAt < olderThan)
            .ToListAsync();

        if (oldEvents.Count > 0)
        {
            db.OutboxEvents.RemoveRange(oldEvents);
            await db.SaveChangesAsync();

            Log.Information(
                "Cleaned up {Count} old outbox events published before {Date}",
                oldEvents.Count, olderThan);
        }

        return oldEvents.Count;
    }
}
