using MediatR;
using TodoApp.Application.Common.Models;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;

public record GetTodoItemsQuery(
    Guid TodoListId,
    bool? IsCompleted = null,
    TodoPriority? Priority = null,
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedList<TodoItemDto>>;

public record TodoItemDto(
    Guid Id,
    string Title,
    string? Description,
    bool IsCompleted,
    DateTime? DueDate,
    TodoPriority Priority,
    DateTime? CompletedAt,
    DateTime CreatedAt);
