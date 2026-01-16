using MediatR;
using TodoApp.Application.Common.Models;

namespace TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;

public record GetTodoListsQuery(
    int Page = 1,
    int PageSize = 20) : IRequest<PaginatedList<TodoListDto>>;

public record TodoListDto(
    Guid Id,
    string Title,
    string? Description,
    int ItemCount,
    int CompletedItemCount,
    DateTime CreatedAt);
