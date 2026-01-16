using MediatR;

namespace TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;

public record CreateTodoListCommand(
    string Title,
    string? Description) : IRequest<Guid>;
