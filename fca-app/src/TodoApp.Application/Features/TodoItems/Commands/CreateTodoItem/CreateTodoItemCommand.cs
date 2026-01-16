using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;

public record CreateTodoItemCommand(
    Guid TodoListId,
    string Title,
    string? Description,
    DateTime? DueDate,
    TodoPriority Priority) : IRequest<Guid>;
