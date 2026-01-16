using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;

public record GetTodoListByIdQuery(Guid Id) : IRequest<TodoListDetailDto>;

public record TodoListDetailDto(
    Guid Id,
    string Title,
    string? Description,
    IReadOnlyCollection<TodoListItemDto> Items,
    DateTime CreatedAt);

public record TodoListItemDto(
    Guid Id,
    string Title,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority);
