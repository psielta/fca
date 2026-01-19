using MediatR;

namespace TodoApp.Application.Features.TodoItems.Commands.IncompleteTodoItem;

public record IncompleteTodoItemCommand(Guid Id) : IRequest;
