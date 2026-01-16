using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;

public class GetTodoListByIdQueryHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTodoListByIdQuery, TodoListDetailDto>
{
    public async Task<TodoListDetailDto> Handle(
        GetTodoListByIdQuery request,
        CancellationToken ct)
    {
        var todoList = await context.TodoLists
            .AsNoTracking()
            .Include(x => x.Items)
            .Where(x => x.Id == request.Id && x.UserId == currentUser.UserId)
            .Select(x => new TodoListDetailDto(
                x.Id,
                x.Title,
                x.Description,
                x.Items
                    .OrderByDescending(i => i.Priority)
                    .ThenBy(i => i.DueDate)
                    .Select(i => new TodoListItemDto(
                        i.Id,
                        i.Title,
                        i.IsCompleted,
                        i.DueDate,
                        i.Priority))
                    .ToList(),
                x.CreatedAt))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(TodoList), request.Id);

        return todoList;
    }
}
