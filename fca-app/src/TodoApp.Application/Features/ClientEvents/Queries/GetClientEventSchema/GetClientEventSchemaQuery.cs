using MediatR;

namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventSchema;

/// <summary>
/// Query para obter o schema completo dos eventos de cliente.
/// </summary>
public record GetClientEventSchemaQuery : IRequest<ClientEventSchemaDto>;
