namespace TodoApp.Application.Common.Events;

public record TodoListDeletedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoListId { get; init; }
    public required DateTime DeletedAt { get; init; }
}
