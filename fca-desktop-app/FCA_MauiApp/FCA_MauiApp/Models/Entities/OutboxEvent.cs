namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents a pending event in the outbox pattern.
/// Events are stored atomically with entity changes and published asynchronously.
/// </summary>
public class OutboxEvent
{
    /// <summary>
    /// Primary key, used for idempotency on the backend.
    /// </summary>
    public Guid EventId { get; set; }

    /// <summary>
    /// ID of the entity this event relates to (TodoList or TodoItem).
    /// </summary>
    public Guid EntityId { get; set; }

    /// <summary>
    /// Event type: TodoListCreated, TodoListUpdated, TodoListDeleted,
    /// TodoItemCreated, TodoItemUpdated, TodoItemCompleted, TodoItemDeleted
    /// </summary>
    public string EventType { get; set; } = string.Empty;

    /// <summary>
    /// ID of the user who triggered this event.
    /// </summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>
    /// Tenant ID for multi-tenancy.
    /// </summary>
    public Guid TenantId { get; set; }

    /// <summary>
    /// Unique identifier for this client/device installation.
    /// </summary>
    public Guid ClientId { get; set; }

    /// <summary>
    /// Local sequence number for ordering events from this client.
    /// </summary>
    public long LocalSequence { get; set; }

    /// <summary>
    /// Timestamp when the event occurred on the client.
    /// </summary>
    public DateTime ClientTimestamp { get; set; }

    /// <summary>
    /// JSON-serialized payload containing the event data.
    /// </summary>
    public string Payload { get; set; } = string.Empty;

    /// <summary>
    /// Timestamp when the event was inserted into the outbox.
    /// </summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Timestamp when the event was successfully published to Kafka.
    /// Null means the event is still pending.
    /// </summary>
    public DateTime? PublishedAt { get; set; }

    /// <summary>
    /// Number of failed publication attempts.
    /// </summary>
    public int RetryCount { get; set; }

    /// <summary>
    /// Last error message from a failed publication attempt.
    /// </summary>
    public string? LastError { get; set; }
}
