namespace TodoApp.Application.Common.Events;

public record TodoItemCompletedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoItemId { get; init; }
    public required Guid TodoListId { get; init; }
    public required string Title { get; init; }
    public required DateTime CompletedAt { get; init; }
}
