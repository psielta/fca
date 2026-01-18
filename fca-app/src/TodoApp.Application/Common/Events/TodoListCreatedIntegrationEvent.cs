namespace TodoApp.Application.Common.Events;

public record TodoListCreatedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoListId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public required string UserId { get; init; }
    public required DateTime CreatedAt { get; init; }
}
