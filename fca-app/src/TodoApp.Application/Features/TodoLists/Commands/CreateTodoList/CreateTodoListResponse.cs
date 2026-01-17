namespace TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;

/// <summary>
/// Response DTO returned when a TodoList is created
/// </summary>
/// <param name="Id">The unique identifier of the created TodoList</param>
/// <param name="Title">The title of the TodoList</param>
/// <param name="Description">The optional description of the TodoList</param>
/// <param name="CreatedAt">The timestamp when the TodoList was created</param>
public record CreateTodoListResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTimeOffset CreatedAt);
