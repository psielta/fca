using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;

public class UpdateTodoItemCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateTodoItemCommand>
{
    public async Task Handle(UpdateTodoItemCommand request, CancellationToken ct)
    {
        var item = await context.TodoItems
            .Include(x => x.TodoList)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TodoList.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoItem), request.Id);

        item.Update(request.Title, request.Description, request.DueDate, request.Priority);

        await context.SaveChangesAsync(ct);
    }
}
