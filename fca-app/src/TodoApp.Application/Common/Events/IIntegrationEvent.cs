namespace TodoApp.Application.Common.Events;

public interface IIntegrationEvent
{
    Guid EventId { get; }
    DateTime OccurredOn { get; }
    string EventType { get; }
    Guid TenantId { get; }
}

public abstract record IntegrationEventBase : IIntegrationEvent
{
    public Guid EventId { get; init; } = Guid.NewGuid();
    public DateTime OccurredOn { get; init; } = DateTime.UtcNow;
    public string EventType => GetType().Name;
    public required Guid TenantId { get; init; }

    /// <summary>
    /// Client device ID that originated this event (for offline sync).
    /// Null if the event originated from a server-side operation.
    /// </summary>
    public Guid? OriginClientId { get; init; }

    /// <summary>
    /// Original client event ID that triggered this integration event (for offline sync).
    /// Null if the event originated from a server-side operation.
    /// </summary>
    public Guid? OriginEventId { get; init; }
}
