using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

/// <summary>
/// Response DTO returned when a TodoItem is created
/// </summary>
/// <param name="Id">The unique identifier of the created TodoItem</param>
/// <param name="Title">The title of the TodoItem</param>
/// <param name="Description">The optional description of the TodoItem</param>
/// <param name="DueDate">The optional due date of the TodoItem</param>
/// <param name="Priority">The priority level of the TodoItem</param>
/// <param name="IsCompleted">Whether the TodoItem is completed (always false for new items)</param>
/// <param name="CreatedAt">The timestamp when the TodoItem was created</param>
public record CreateTodoItemResponse(
    Guid Id,
    string Title,
    string? Description,
    DateTime? DueDate,
    TodoPriority Priority,
    bool IsCompleted,
    DateTimeOffset CreatedAt);
