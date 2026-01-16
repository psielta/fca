using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Common.Models;

namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;

public class GetTodoItemsQueryHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTodoItemsQuery, PaginatedList<TodoItemDto>>
{
    public async Task<PaginatedList<TodoItemDto>> Handle(
        GetTodoItemsQuery request,
        CancellationToken ct)
    {
        var query = context.TodoItems
            .AsNoTracking()
            .Where(x => x.TodoListId == request.TodoListId)
            .Where(x => x.TodoList.UserId == currentUser.UserId);

        if (request.IsCompleted.HasValue)
            query = query.Where(x => x.IsCompleted == request.IsCompleted.Value);

        if (request.Priority.HasValue)
            query = query.Where(x => x.Priority == request.Priority.Value);

        var projectedQuery = query
            .OrderByDescending(x => x.Priority)
            .ThenBy(x => x.DueDate)
            .Select(x => new TodoItemDto(
                x.Id,
                x.Title,
                x.Description,
                x.IsCompleted,
                x.DueDate,
                x.Priority,
                x.CompletedAt,
                x.CreatedAt));

        return await PaginatedList<TodoItemDto>.CreateAsync(
            projectedQuery,
            request.Page,
            request.PageSize,
            ct);
    }
}
