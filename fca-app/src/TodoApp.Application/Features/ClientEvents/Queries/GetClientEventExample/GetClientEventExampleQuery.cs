using MediatR;
using TodoApp.Application.Common.Events;

namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventExample;

/// <summary>
/// Query para obter um exemplo de evento de cliente para um tipo específico.
/// </summary>
/// <param name="EventType">Tipo do evento (e.g., TodoItemCreated, TodoListUpdated)</param>
public record GetClientEventExampleQuery(string EventType) : IRequest<ClientTodoEvent?>;
