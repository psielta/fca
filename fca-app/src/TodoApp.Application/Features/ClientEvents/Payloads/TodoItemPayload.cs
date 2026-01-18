using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.ClientEvents.Payloads;

/// <summary>
/// Payload for TodoItem events received from clients.
/// </summary>
public record TodoItemPayload
{
    public required string Title { get; init; }
    public string? Description { get; init; }
    public DateTime? DueDate { get; init; }
    public TodoPriority Priority { get; init; }
    public required Guid TodoListId { get; init; }
    public bool IsCompleted { get; init; }
}
