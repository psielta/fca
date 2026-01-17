using MediatR;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;

public class CreateTodoListCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateTodoListCommand, CreateTodoListResponse>
{
    public async Task<CreateTodoListResponse> Handle(CreateTodoListCommand request, CancellationToken ct)
    {
        var todoList = TodoList.Create(
            request.Title,
            request.Description,
            currentUser.UserId!);

        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync(ct);

        return new CreateTodoListResponse(
            todoList.Id,
            todoList.Title,
            todoList.Description,
            todoList.CreatedAt);
    }
}
