using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoItems.Commands.IncompleteTodoItem;

public class IncompleteTodoItemCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<IncompleteTodoItemCommand>
{
    public async Task Handle(IncompleteTodoItemCommand request, CancellationToken ct)
    {
        var item = await context.TodoItems
            .Include(x => x.TodoList)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TodoList.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoItem), request.Id);

        item.Uncomplete();

        await context.SaveChangesAsync(ct);
    }
}
