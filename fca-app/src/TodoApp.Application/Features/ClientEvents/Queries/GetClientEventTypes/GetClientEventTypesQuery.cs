using MediatR;

namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventTypes;

/// <summary>
/// Query para obter os tipos de eventos de cliente aceitos.
/// </summary>
public record GetClientEventTypesQuery : IRequest<ClientEventTypesDto>;
