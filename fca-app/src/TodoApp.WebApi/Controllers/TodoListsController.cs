using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoApp.Application.Common.Models;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.Application.Features.TodoLists.Commands.DeleteTodoList;
using TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;

namespace TodoApp.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class TodoListsController(ISender sender) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<PaginatedList<TodoListDto>>> GetAll(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        return Ok(await sender.Send(new GetTodoListsQuery(page, pageSize), ct));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<TodoListDetailDto>> GetById(Guid id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetTodoListByIdQuery(id), ct));
    }

    [HttpPost]
    public async Task<ActionResult<Guid>> Create(CreateTodoListCommand command, CancellationToken ct)
    {
        var id = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, UpdateTodoListCommand command, CancellationToken ct)
    {
        if (id != command.Id) return BadRequest();
        await sender.Send(command, ct);
        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        await sender.Send(new DeleteTodoListCommand(id), ct);
        return NoContent();
    }
}
