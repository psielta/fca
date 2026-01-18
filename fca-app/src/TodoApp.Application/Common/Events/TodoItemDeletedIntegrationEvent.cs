namespace TodoApp.Application.Common.Events;

public record TodoItemDeletedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoItemId { get; init; }
    public required Guid TodoListId { get; init; }
    public required DateTime DeletedAt { get; init; }
}
