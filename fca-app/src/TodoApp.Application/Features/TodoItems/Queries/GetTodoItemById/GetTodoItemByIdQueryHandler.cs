using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;

public class GetTodoItemByIdQueryHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<GetTodoItemByIdQuery, TodoItemDetailDto>
{
    public async Task<TodoItemDetailDto> Handle(
        GetTodoItemByIdQuery request,
        CancellationToken ct)
    {
        var item = await context.TodoItems
            .AsNoTracking()
            .Include(x => x.TodoList)
            .Where(x => x.Id == request.Id && x.TodoList.UserId == currentUser.UserId)
            .Select(x => new TodoItemDetailDto(
                x.Id,
                x.Title,
                x.Description,
                x.IsCompleted,
                x.DueDate,
                x.Priority,
                x.CompletedAt,
                x.TodoListId,
                x.TodoList.Title,
                x.CreatedAt))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(nameof(TodoItem), request.Id);

        return item;
    }
}
