using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Common.Models;

namespace TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;

public class GetTodoListsQueryHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTodoListsQuery, PaginatedList<TodoListDto>>
{
    public async Task<PaginatedList<TodoListDto>> Handle(
        GetTodoListsQuery request,
        CancellationToken ct)
    {
        var query = context.TodoLists
            .AsNoTracking()
            .Where(x => x.UserId == currentUser.UserId)
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new TodoListDto(
                x.Id,
                x.Title,
                x.Description,
                x.Items.Count,
                x.Items.Count(i => i.IsCompleted),
                x.CreatedAt));

        return await PaginatedList<TodoListDto>.CreateAsync(
            query,
            request.Page,
            request.PageSize,
            ct);
    }
}
