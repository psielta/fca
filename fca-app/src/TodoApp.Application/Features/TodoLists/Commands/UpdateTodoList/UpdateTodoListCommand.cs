using MediatR;

namespace TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;

public record UpdateTodoListCommand(
    Guid Id,
    string Title,
    string? Description) : IRequest;
