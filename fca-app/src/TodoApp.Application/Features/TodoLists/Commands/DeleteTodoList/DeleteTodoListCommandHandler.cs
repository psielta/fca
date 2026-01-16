using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoLists.Commands.DeleteTodoList;

public class DeleteTodoListCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<DeleteTodoListCommand>
{
    public async Task Handle(DeleteTodoListCommand request, CancellationToken ct)
    {
        var todoList = await context.TodoLists
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoList), request.Id);

        context.TodoLists.Remove(todoList);
        await context.SaveChangesAsync(ct);
    }
}
