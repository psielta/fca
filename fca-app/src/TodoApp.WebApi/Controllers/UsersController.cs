using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Features.Users.Commands.AddPermissionToUser;
using TodoApp.Application.Features.Users.Commands.AddRoleToUser;
using TodoApp.Application.Features.Users.Commands.CreateUser;
using TodoApp.Application.Features.Users.Commands.DeleteUser;
using TodoApp.Application.Features.Users.Commands.RemovePermissionFromUser;
using TodoApp.Application.Features.Users.Commands.RemoveRoleFromUser;
using TodoApp.Application.Features.Users.Commands.UpdateUser;
using TodoApp.Application.Features.Users.Models;
using TodoApp.Application.Features.Users.Queries.GetUserById;
using TodoApp.Application.Features.Users.Queries.GetUserPermissions;
using TodoApp.Application.Features.Users.Queries.GetUsers;
using TodoApp.WebApi.Extensions;

namespace TodoApp.WebApi.Controllers;

/// <summary>
/// Controller para gerenciamento de usuários
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Authorize]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status403Forbidden)]
[EnableRateLimiting(RateLimitingExtensions.AuthenticatedPolicy)]
public class UsersController(ISender sender) : ControllerBase
{
    /// <summary>
    /// Lista todos os usuários
    /// </summary>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista de usuários</returns>
    /// <response code="200">Retorna a lista de usuários</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpGet]
    [Authorize(Policy = Permissions.Users.View)]
    [ProducesResponseType(typeof(IReadOnlyList<UserSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> GetAll(CancellationToken ct = default)
    {
        return Ok(await sender.Send(new GetUsersQuery(), ct));
    }

    /// <summary>
    /// Lista todas as roles disponíveis no sistema
    /// </summary>
    /// <returns>Lista de roles disponíveis</returns>
    /// <response code="200">Retorna a lista de roles</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpGet("roles")]
    [Authorize(Policy = Permissions.Users.View)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<string>> GetAvailableRoles()
    {
        return Ok(Roles.All);
    }

    /// <summary>
    /// Lista todas as permissões disponíveis no sistema
    /// </summary>
    /// <returns>Lista de permissões disponíveis</returns>
    /// <response code="200">Retorna a lista de permissões</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpGet("permissions")]
    [Authorize(Policy = Permissions.Users.View)]
    [ProducesResponseType(typeof(IReadOnlyList<PermissionDefinition>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<PermissionDefinition>> GetAvailablePermissions()
    {
        return Ok(Permissions.AllDefinitions);
    }

    /// <summary>
    /// Obtém um usuário específico pelo ID
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Detalhes do usuário</returns>
    /// <response code="200">Retorna o usuário</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpGet("{id}")]
    [Authorize(Policy = Permissions.Users.View)]
    [ProducesResponseType(typeof(UserDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UserDto>> GetById(string id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetUserByIdQuery(id), ct));
    }

    /// <summary>
    /// Cria um novo usuário
    /// </summary>
    /// <param name="command">Dados do novo usuário</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Usuário criado</returns>
    /// <response code="201">Usuário criado com sucesso</response>
    /// <response code="400">Dados de entrada inválidos</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    [HttpPost]
    [Authorize(Policy = Permissions.Users.Create)]
    [ProducesResponseType(typeof(CreateUserResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CreateUserResponse>> Create(CreateUserCommand command, CancellationToken ct)
    {
        var response = await sender.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = response.Id }, response);
    }

    /// <summary>
    /// Atualiza um usuário existente
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="command">Dados atualizados do usuário</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Usuário atualizado com sucesso</response>
    /// <response code="400">ID da rota não confere com o corpo da requisição ou dados inválidos</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpPut("{id}")]
    [Authorize(Policy = Permissions.Users.Edit)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(string id, UpdateUserCommand command, CancellationToken ct)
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
    /// Exclui um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Usuário excluído com sucesso</response>
    /// <response code="400">Não é possível excluir a si mesmo ou último admin</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpDelete("{id}")]
    [Authorize(Policy = Permissions.Users.Delete)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(string id, CancellationToken ct)
    {
        await sender.Send(new DeleteUserCommand(id), ct);
        return NoContent();
    }

    /// <summary>
    /// Obtém as roles de um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista de roles do usuário</returns>
    /// <response code="200">Retorna as roles do usuário</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpGet("{id}/roles")]
    [Authorize(Policy = Permissions.Users.View)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetRoles(string id, CancellationToken ct)
    {
        var user = await sender.Send(new GetUserByIdQuery(id), ct);
        return Ok(user.Roles);
    }

    /// <summary>
    /// Adiciona uma role a um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="request">Dados da role</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Role adicionada com sucesso</response>
    /// <response code="400">Role inválida ou usuário já possui a role</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpPost("{id}/roles")]
    [Authorize(Policy = Permissions.Users.ManageRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddRole(string id, [FromBody] AddRoleRequest request, CancellationToken ct)
    {
        await sender.Send(new AddRoleToUserCommand(id, request.RoleName), ct);
        return NoContent();
    }

    /// <summary>
    /// Remove uma role de um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="role">Nome da role a ser removida</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Role removida com sucesso</response>
    /// <response code="400">Usuário não possui a role ou é o último admin</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpDelete("{id}/roles/{role}")]
    [Authorize(Policy = Permissions.Users.ManageRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemoveRole(string id, string role, CancellationToken ct)
    {
        await sender.Send(new RemoveRoleFromUserCommand(id, role), ct);
        return NoContent();
    }

    /// <summary>
    /// Obtém as permissões de um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Lista de permissões do usuário</returns>
    /// <response code="200">Retorna as permissões do usuário</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpGet("{id}/permissions")]
    [Authorize(Policy = Permissions.Users.View)]
    [ProducesResponseType(typeof(IReadOnlyList<string>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<string>>> GetPermissions(string id, CancellationToken ct)
    {
        return Ok(await sender.Send(new GetUserPermissionsQuery(id), ct));
    }

    /// <summary>
    /// Adiciona uma permissão a um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="request">Dados da permissão</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Permissão adicionada com sucesso</response>
    /// <response code="400">Permissão inválida ou usuário já possui a permissão</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpPost("{id}/permissions")]
    [Authorize(Policy = Permissions.Users.ManagePermissions)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AddPermission(string id, [FromBody] AddPermissionRequest request, CancellationToken ct)
    {
        await sender.Send(new AddPermissionToUserCommand(id, request.Permission), ct);
        return NoContent();
    }

    /// <summary>
    /// Remove uma permissão de um usuário
    /// </summary>
    /// <param name="id">ID do usuário</param>
    /// <param name="permission">Nome da permissão a ser removida</param>
    /// <param name="ct">Token de cancelamento</param>
    /// <returns>Sem conteúdo em caso de sucesso</returns>
    /// <response code="204">Permissão removida com sucesso</response>
    /// <response code="400">Usuário não possui a permissão</response>
    /// <response code="401">Usuário não autenticado</response>
    /// <response code="403">Usuário não possui permissão</response>
    /// <response code="404">Usuário não encontrado</response>
    [HttpDelete("{id}/permissions/{permission}")]
    [Authorize(Policy = Permissions.Users.ManagePermissions)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> RemovePermission(string id, string permission, CancellationToken ct)
    {
        await sender.Send(new RemovePermissionFromUserCommand(id, permission), ct);
        return NoContent();
    }
}

/// <summary>
/// Request para adicionar role
/// </summary>
/// <param name="RoleName">Nome da role</param>
public record AddRoleRequest(string RoleName);

/// <summary>
/// Request para adicionar permissão
/// </summary>
/// <param name="Permission">Nome da permissão</param>
public record AddPermissionRequest(string Permission);
