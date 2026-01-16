using MediatR;

namespace TodoApp.Application.Features.TodoItems.Commands.DeleteTodoItem;

public record DeleteTodoItemCommand(Guid Id) : IRequest;
