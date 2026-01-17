using MediatR;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

public class CreateTodoItemCommandHandler(
    IApplicationDbContext context,
    ICurrentUserService currentUser)
    : IRequestHandler<CreateTodoItemCommand, CreateTodoItemResponse>
{
    public async Task<CreateTodoItemResponse> Handle(CreateTodoItemCommand request, CancellationToken ct)
    {
        var todoList = await context.TodoLists
            .FirstOrDefaultAsync(x => x.Id == request.TodoListId && x.UserId == currentUser.UserId, ct)
            ?? throw new InvalidReferenceException(nameof(TodoList), request.TodoListId);

        var item = TodoItem.Create(
            request.Title,
            request.Description,
            request.DueDate,
            request.Priority,
            todoList.Id);

        context.TodoItems.Add(item);
        await context.SaveChangesAsync(ct);

        return new CreateTodoItemResponse(
            item.Id,
            item.Title,
            item.Description,
            item.DueDate,
            item.Priority,
            item.IsCompleted,
            item.CreatedAt);
    }
}
