namespace TodoApp.Application.Features.ClientEvents.Payloads;

/// <summary>
/// Payload for TodoList events received from clients.
/// </summary>
public record TodoListPayload
{
    public required string Title { get; init; }
    public string? Description { get; init; }
}
