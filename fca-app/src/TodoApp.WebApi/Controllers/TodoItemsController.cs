using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Models;
using TodoApp.Application.Features.TodoItems.Commands.CompleteTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.IncompleteTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.DeleteTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;
using TodoApp.Domain.Enums;
using TodoApp.WebApi.Extensions;

namespace TodoApp.WebApi.Controllers;

/// <summary>
/// Controller para gerenciamento de itens de tarefa
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
[EnableRateLimiting(RateLimitingExtensions.AuthenticatedPolicy)]
public class TodoItemsController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Lista todos os itens de uma lista de tarefas com filtros opcionais
    /// </summary>
    /// <param name="todoListId">ID da lista de tarefas (obrigatório)</param>
    /// <param name="isCompleted">Filtrar por status de conclusão (opcional)</param>
    /// <param name="priority">Filtrar por prioridade: 0=Low, 1=Medium, 2=High, 3=Critical (opcional)</param>
    /// <param name="page">Número da página (padrão: 1)</param>
    /// <param name="pageSize">Quantidade de itens por página (padrão: 20)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista paginada de itens de tarefa</returns>
    /// <response code="200">Retorna a lista paginada de itens de tarefa</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpGet]
    [Authorize(Policy = Permissions.TodoItems.View)]
    [ProducesResponseType(typeof(PaginatedList<TodoItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaginatedList<TodoItemDto>>> GetAll(
        [FromQuery] Guid todoListId,
        [FromQuery] bool? isCompleted = null,
        [FromQuery] TodoPriority? priority = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await sender.Send(
            new GetTodoItemsQuery(todoListId, isCompleted, priority, page, pageSize), ct));
    }

    /// <summary>
    /// Obtém um item de tarefa específico pelo ID
    /// </summary>
    /// <param name="id">ID do item de tarefa (GUID)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Detalhes do item de tarefa</returns>
    /// <response code="200">Retorna o item de tarefa</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Item de tarefa não encontrado</response>
    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.TodoItems.View)]
    [ProducesResponseType(typeof(TodoItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TodoItemDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetTodoItemByIdQuery(id), ct));
    }

    /// <summary>
    /// Cria um novo item de tarefa
    /// </summary>
    /// <param name="command">Dados do novo item de tarefa</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Item de tarefa criado</returns>
    /// <response code="201">Item de tarefa criado com sucesso</response>
    /// <response code="400">Dados de entrada inválidos</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="422">Lista de tarefas referenciada não encontrada</response>
    [HttpPost]
    [Authorize(Policy = Permissions.TodoItems.Create)]
    [ProducesResponseType(typeof(CreateTodoItemResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<CreateTodoItemResponse>> Create(CreateTodoItemCommand command, CancellationToken ct)
    {
        var response = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>
    /// Atualiza um item de tarefa existente
    /// </summary>
    /// <param name="id">ID do item de tarefa (GUID)</param>
    /// <param name="command">Dados atualizados do item de tarefa</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Item de tarefa atualizado com sucesso</response>
    /// <response code="400">ID da rota não confere com o corpo da requisição ou dados inválidos</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Item de tarefa não encontrado</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.TodoItems.Edit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(Guid id, UpdateTodoItemCommand command, CancellationToken ct)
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
    /// Marca um item de tarefa como concluído
    /// </summary>
    /// <param name="id">ID do item de tarefa (GUID)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Item de tarefa marcado como concluído</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Item de tarefa não encontrado</response>
    [HttpPatch("{id:guid}/complete")]
    [Authorize(Policy = Permissions.TodoItems.Complete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        await sender.Send(new CompleteTodoItemCommand(id), ct);
        return NoContent();
    }

    /// <summary>
    /// Marca um item de tarefa como nao concluido
    /// </summary>
    /// <param name="id">ID do item de tarefa (GUID)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Item de tarefa marcado como nao concluido</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Item de tarefa não encontrado</response>
    [HttpPatch("{id:guid}/incomplete")]
    [Authorize(Policy = Permissions.TodoItems.Complete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Incomplete(Guid id, CancellationToken ct)
    {
        await sender.Send(new IncompleteTodoItemCommand(id), ct);
        return NoContent();
    }

    /// <summary>
    /// Exclui um item de tarefa
    /// </summary>
    /// <param name="id">ID do item de tarefa (GUID)</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Item de tarefa excluído com sucesso</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Item de tarefa não encontrado</response>
    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.TodoItems.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteTodoItemCommand(id), ct);
        return NoContent();
    }
}
