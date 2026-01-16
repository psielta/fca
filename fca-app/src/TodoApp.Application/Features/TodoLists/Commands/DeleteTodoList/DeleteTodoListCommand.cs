using MediatR;

namespace TodoApp.Application.Features.TodoLists.Commands.DeleteTodoList;

public record DeleteTodoListCommand(Guid Id) : IRequest;
