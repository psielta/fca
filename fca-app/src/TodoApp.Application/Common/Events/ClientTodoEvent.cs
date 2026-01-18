namespace TodoApp.Application.Common.Events;

/// <summary>
/// Represents an event received from a client device (offline sync).
/// This is the contract for events published to the todo-client-events.{tenantId} topic.
/// </summary>
public record ClientTodoEvent
{
    /// <summary>
    /// Unique identifier for this event (used for idempotency).
    /// </summary>
    public required Guid EventId { get; init; }

    /// <summary>
    /// The ID of the entity this event relates to (TodoList or TodoItem).
    /// </summary>
    public required Guid EntityId { get; init; }

    /// <summary>
    /// The type of event: TodoListCreated, TodoListUpdated, TodoListDeleted,
    /// TodoItemCreated, TodoItemUpdated, TodoItemCompleted, TodoItemDeleted.
    /// </summary>
    public required string EventType { get; init; }

    /// <summary>
    /// The user ID who performed the action.
    /// </summary>
    public required string UserId { get; init; }

    /// <summary>
    /// The tenant ID for multi-tenancy isolation.
    /// </summary>
    public required Guid TenantId { get; init; }

    /// <summary>
    /// UUID of the client device that generated this event.
    /// </summary>
    public required Guid ClientId { get; init; }

    /// <summary>
    /// Local sequence number on the device (for ordering events from the same client).
    /// </summary>
    public required long LocalSequence { get; init; }

    /// <summary>
    /// Timestamp when the event occurred on the client (used for conflict resolution).
    /// </summary>
    public required DateTimeOffset ClientTimestamp { get; init; }

    /// <summary>
    /// JSON-serialized payload containing the entity data.
    /// </summary>
    public required string Payload { get; init; }
}
