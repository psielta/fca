using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TodoApp.Application.Common.Events;
using TodoApp.Application.Features.ClientEvents.Queries.GetClientEventExample;
using TodoApp.Application.Features.ClientEvents.Queries.GetClientEventSchema;
using TodoApp.Application.Features.ClientEvents.Queries.GetClientEventTypes;
using TodoApp.WebApi.Extensions;

namespace TodoApp.WebApi.Controllers;

/// <summary>
/// Controller para documentação dos eventos de cliente aceitos pelo sistema.
/// Endpoints públicos para facilitar a implementação do frontend.
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/client-events")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitingExtensions.AnonymousPolicy)]
public class ClientEventsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Retorna o schema completo dos eventos de cliente.
    /// </summary>
    /// <remarks>
    /// Este endpoint retorna a estrutura do envelope ClientTodoEvent
    /// e os schemas dos payloads para TodoList e TodoItem.
    /// </remarks>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Schema completo dos eventos</returns>
    /// <response code="200">Retorna o schema dos eventos</response>
    [HttpGet("schema")]
    [ProducesResponseType(typeof(ClientEventSchemaDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClientEventSchemaDto>> GetSchema(CancellationToken ct)
        => Ok(await sender.Send(new GetClientEventSchemaQuery(), ct));

    /// <summary>
    /// Retorna os tipos de eventos aceitos com descrições.
    /// </summary>
    /// <remarks>
    /// Este endpoint retorna todos os tipos de eventos que podem ser
    /// publicados no tópico todo-client-events.{tenantId}, incluindo
    /// descrições, tipos de payload esperados e valores válidos para enums.
    /// </remarks>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista de tipos de eventos aceitos</returns>
    /// <response code="200">Retorna os tipos de eventos</response>
    [HttpGet("types")]
    [ProducesResponseType(typeof(ClientEventTypesDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ClientEventTypesDto>> GetTypes(CancellationToken ct)
        => Ok(await sender.Send(new GetClientEventTypesQuery(), ct));

    /// <summary>
    /// Retorna um exemplo completo de evento para um tipo específico.
    /// </summary>
    /// <remarks>
    /// Este endpoint gera um exemplo completo de evento com dados fictícios
    /// para o tipo de evento especificado. Útil para entender a estrutura
    /// esperada ao publicar eventos.
    ///
    /// Tipos válidos:
    /// - TodoListCreated
    /// - TodoListUpdated
    /// - TodoListDeleted
    /// - TodoItemCreated
    /// - TodoItemUpdated
    /// - TodoItemCompleted
    /// - TodoItemDeleted
    /// </remarks>
    /// <param name="eventType">Tipo do evento (case-insensitive)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Exemplo completo do evento</returns>
    /// <response code="200">Retorna o exemplo do evento</response>
    /// <response code="404">Tipo de evento não encontrado</response>
    [HttpGet("example/{eventType}")]
    [ProducesResponseType(typeof(ClientTodoEvent), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ClientTodoEvent>> GetExample(
        string eventType,
        CancellationToken ct)
    {
        var result = await sender.Send(new GetClientEventExampleQuery(eventType), ct);
        return result is null ? NotFound() : Ok(result);
    }
}
