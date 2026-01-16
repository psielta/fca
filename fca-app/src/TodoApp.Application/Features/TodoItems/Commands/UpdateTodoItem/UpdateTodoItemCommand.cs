using MediatR;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;

public record UpdateTodoItemCommand(
    Guid Id,
    string Title,
    string? Description,
    DateTime? DueDate,
    TodoPriority Priority) : IRequest;
