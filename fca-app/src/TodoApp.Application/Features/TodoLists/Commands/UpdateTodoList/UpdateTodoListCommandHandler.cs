using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;

public class UpdateTodoListCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<UpdateTodoListCommand>
{
    public async Task Handle(UpdateTodoListCommand request, CancellationToken ct)
    {
        var todoList = await context.TodoLists
            .FirstOrDefaultAsync(x => x.Id == request.Id && x.UserId == currentUser.UserId, ct)
            ?? throw new NotFoundException(nameof(TodoList), request.Id);

        todoList.Update(request.Title, request.Description);

        await context.SaveChangesAsync(ct);
    }
}
