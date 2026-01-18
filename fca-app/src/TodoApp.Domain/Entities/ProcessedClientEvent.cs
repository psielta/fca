namespace TodoApp.Domain.Entities;

/// <summary>
/// Tracks client events that have been processed for idempotency.
/// Prevents duplicate processing when the same event is received multiple times.
/// </summary>
public class ProcessedClientEvent
{
    /// <summary>
    /// The unique event ID from the client (primary key).
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// UUID of the client device that generated this event.
    /// </summary>
    public Guid ClientId { get; set; }

    /// <summary>
    /// The tenant ID for multi-tenancy isolation.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// The type of event that was processed.
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// When the event was processed by the server.
    /// </summary>
    public DateTime ProcessedAt { get; set; }
}
