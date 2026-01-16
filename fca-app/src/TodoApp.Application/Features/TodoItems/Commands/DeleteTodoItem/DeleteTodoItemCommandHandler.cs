using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoItems.Commands.DeleteTodoItem;

public class DeleteTodoItemCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteTodoItemCommand>
{
    public async Task Handle(DeleteTodoItemCommand request, CancellationToken ct)
    {
        var item = await context.TodoItems
            .Include(x => x.TodoList)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TodoList.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoItem), request.Id);

        context.TodoItems.Remove(item);
        await context.SaveChangesAsync(ct);
    }
}
