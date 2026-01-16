using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;

public record GetTodoItemByIdQuery(Guid Id) : IRequest<TodoItemDetailDto>;

public record TodoItemDetailDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority,
    DateTime? CompletedAt,
    Guid TodoListId,
    string TodoListTitle,
    DateTime CreatedAt);
