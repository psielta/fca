using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Models;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.Application.Features.TodoLists.Commands.DeleteTodoList;
using TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;
using TodoApp.WebApi.Extensions;

namespace TodoApp.WebApi.Controllers;

/// <summary>
/// Controller para gerenciamento de listas de tarefas
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
[EnableRateLimiting(RateLimitingExtensions.AuthenticatedPolicy)]
public class TodoListsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Lista todas as listas de tarefas do usuário autenticado
    /// </summary>
    /// <param name="page">Número da página (padrão: 1)</param>
    /// <param name="pageSize">Quantidade de itens por página (padrão: 20)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista paginada de listas de tarefas</returns>
    /// <response code="200">Retorna a lista paginada de listas de tarefas</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpGet]
    [Authorize(Policy = Permissions.TodoLists.View)]
    [ProducesResponseType(typeof(PaginatedList<TodoListDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedList<TodoListDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await sender.Send(new GetTodoListsQuery(page, pageSize), ct));
    }

    /// <summary>
    /// Obtém uma lista de tarefas específica pelo ID
    /// </summary>
    /// <param name="id">ID da lista de tarefas (GUID)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Detalhes da lista de tarefas com seus itens</returns>
    /// <response code="200">Retorna a lista de tarefas com seus itens</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Lista de tarefas não encontrada</response>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.TodoLists.View)]
    [ProducesResponseType(typeof(TodoListDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodoListDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetTodoListByIdQuery(id), ct));
    }

    /// <summary>
    /// Cria uma nova lista de tarefas
    /// </summary>
    /// <param name="command">Dados da nova lista de tarefas</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista de tarefas criada</returns>
    /// <response code="201">Lista de tarefas criada com sucesso</response>
    /// <response code="400">Dados de entrada inválidos</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpPost]
    [Authorize(Policy = Permissions.TodoLists.Create)]
    [ProducesResponseType(typeof(CreateTodoListResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreateTodoListResponse>> Create(CreateTodoListCommand command, CancellationToken ct)
    {
        var response = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>
    /// Atualiza uma lista de tarefas existente
    /// </summary>
    /// <param name="id">ID da lista de tarefas (GUID)</param>
    /// <param name="command">Dados atualizados da lista de tarefas</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Lista de tarefas atualizada com sucesso</response>
    /// <response code="400">ID da rota não confere com o corpo da requisição ou dados inválidos</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Lista de tarefas não encontrada</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.TodoLists.Edit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, UpdateTodoListCommand command, CancellationToken ct)
    {
        if (id != command.Id)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Erro de Validação",
                Detail = "O ID da rota não confere com o ID do corpo da requisição",
                Status = StatusCodes.Status400BadRequest
            });
        }

        await sender.Send(command, ct);
        return NoContent();
    }

    /// <summary>
    /// Exclui uma lista de tarefas
    /// </summary>
    /// <param name="id">ID da lista de tarefas (GUID)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Lista de tarefas excluída com sucesso</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Lista de tarefas não encontrada</response>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.TodoLists.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteTodoListCommand(id), ct);
        return NoContent();
    }
}
