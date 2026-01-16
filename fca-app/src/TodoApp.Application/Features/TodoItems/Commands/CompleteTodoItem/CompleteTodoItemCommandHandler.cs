using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoItems.Commands.CompleteTodoItem;

public class CompleteTodoItemCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<CompleteTodoItemCommand>
{
    public async Task Handle(CompleteTodoItemCommand request, CancellationToken ct)
    {
        var item = await context.TodoItems
            .Include(x => x.TodoList)
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.TodoList.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoItem), request.Id);

        item.Complete();

        await context.SaveChangesAsync(ct);
    }
}
