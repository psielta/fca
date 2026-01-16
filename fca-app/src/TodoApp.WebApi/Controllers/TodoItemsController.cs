using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoApp.Application.Common.Models;
using TodoApp.Application.Features.TodoItems.Commands.CompleteTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.DeleteTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;
using TodoApp.Domain.Enums;

namespace TodoApp.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TodoItemsController(ISender sender) : ControllerBase
{
    [HttpGet]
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

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TodoItemDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetTodoItemByIdQuery(id), ct));
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateTodoItemCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateTodoItemCommand command, CancellationToken ct)
    {
        if (id != command.Id) return BadRequest();
        await sender.Send(command, ct);
        return NoContent();
    }

    [HttpPatch("{id:guid}/complete")]
    public async Task<IActionResult> Complete(Guid id, CancellationToken ct)
    {
        await sender.Send(new CompleteTodoItemCommand(id), ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteTodoItemCommand(id), ct);
        return NoContent();
    }
}
