using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;

namespace FCA_MauiApp.Services.Outbox;

/// <summary>
/// Service for managing outbox events.
/// </summary>
public interface IOutboxService
{
    /// <summary>
    /// Adds an event to the outbox within the provided DbContext.
    /// This must be called within the same transaction as the entity change.
    /// </summary>
    /// <typeparam name="TPayload">Type of the event payload.</typeparam>
    /// <param name="db">DbContext to use (for transaction atomicity).</param>
    /// <param name="entityId">ID of the affected entity.</param>
    /// <param name="eventType">Type of event.</param>
    /// <param name="payload">Event payload.</param>
    /// <returns>The created outbox event.</returns>
    Task<OutboxEvent> AddEventAsync<TPayload>(AppDbContext db, Guid entityId, string eventType, TPayload payload);

    /// <summary>
    /// Gets all pending (unpublished) events ordered by local sequence.
    /// </summary>
    /// <param name="limit">Maximum number of events to return.</param>
    /// <returns>List of pending events.</returns>
    Task<List<OutboxEvent>> GetPendingEventsAsync(int limit = 100);

    /// <summary>
    /// Marks an event as successfully published.
    /// </summary>
    /// <param name="eventId">ID of the event to mark.</param>
    Task MarkAsPublishedAsync(Guid eventId);

    /// <summary>
    /// Marks an event as failed with an error message.
    /// </summary>
    /// <param name="eventId">ID of the event.</param>
    /// <param name="error">Error message.</param>
    Task MarkAsFailedAsync(Guid eventId, string error);

    /// <summary>
    /// Gets the count of pending events.
    /// </summary>
    Task<int> GetPendingCountAsync();

    /// <summary>
    /// Deletes old published events for cleanup.
    /// </summary>
    /// <param name="olderThan">Delete events published before this date.</param>
    /// <returns>Number of deleted events.</returns>
    Task<int> CleanupOldEventsAsync(DateTime olderThan);
}
