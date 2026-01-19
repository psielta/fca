namespace TodoApp.Application.Common.Events;

public record TodoItemUncompletedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoItemId { get; init; }
    public required Guid TodoListId { get; init; }
    public required string Title { get; init; }
    public required DateTime UncompletedAt { get; init; }
}
