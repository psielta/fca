namespace TodoApp.Application.Common.Events;

public record TodoListUpdatedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoListId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required DateTime UpdatedAt { get; init; }
}
