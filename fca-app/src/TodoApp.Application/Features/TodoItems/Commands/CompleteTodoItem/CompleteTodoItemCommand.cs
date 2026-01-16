using MediatR;

namespace TodoApp.Application.Features.TodoItems.Commands.CompleteTodoItem;

public record CompleteTodoItemCommand(Guid Id) : IRequest;
