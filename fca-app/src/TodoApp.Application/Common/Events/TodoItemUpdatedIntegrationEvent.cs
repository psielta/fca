namespace TodoApp.Application.Common.Events;

public record TodoItemUpdatedIntegrationEvent : IntegrationEventBase
{
    public required Guid TodoItemId { get; init; }
    public required Guid TodoListId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public DateTime? DueDate { get; init; }
    public required string Priority { get; init; }
    public required DateTime UpdatedAt { get; init; }
}
