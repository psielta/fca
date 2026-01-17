using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Infrastructure.Identity;
using TodoApp.WebApi.Extensions;

namespace TodoApp.WebApi.Controllers;

/// <summary>
/// Controller responsável pela autenticação de usuários
/// </summary>
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[Produces("application/json")]
[EnableRateLimiting(RateLimitingExtensions.AnonymousPolicy)]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    IJwtService jwtService) : ControllerBase
{
    private const string PermissionClaimType = "permission";

    /// <summary>
    /// Registra um novo usuário no sistema
    /// </summary>
    /// <param name="command">Dados do usuário para registro</param>
    /// <returns>Token JWT e informações do usuário</returns>
    /// <response code="200">Usuário registrado com sucesso</response>
    /// <response code="400">Email já está em uso ou dados inválidos</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<AuthResponse>> Register(RegisterCommand command)
    {
        var existingUser = await userManager.FindByEmailAsync(command.Email);
        if (existingUser != null)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Erro de Validação",
                Detail = "Email já está em uso",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var user = new ApplicationUser
        {
            UserName = command.Email,
            Email = command.Email,
            FullName = command.FullName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, command.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Erro de Validação",
                Detail = string.Join("; ", result.Errors.Select(e => e.Description)),
                Status = StatusCodes.Status400BadRequest
            });
        }

        // Assign default User role and permissions to new users
        await userManager.AddToRoleAsync(user, Roles.User);
        var defaultPermissions = Roles.GetDefaultPermissions(Roles.User);
        foreach (var permission in defaultPermissions)
        {
            await userManager.AddClaimAsync(user, new Claim(PermissionClaimType, permission));
        }

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsAsync(user, roles);
        var token = jwtService.GenerateToken(user.Id, user.Email!, user.FullName, roles, permissions);

        return Ok(new AuthResponse(
            token,
            user.Email!,
            user.FullName,
            jwtService.GetExpirationTime()));
    }

    /// <summary>
    /// Autentica um usuário existente
    /// </summary>
    /// <param name="command">Credenciais do usuário</param>
    /// <returns>Token JWT e informações do usuário</returns>
    /// <response code="200">Autenticação bem-sucedida</response>
    /// <response code="401">Credenciais inválidas</response>
    [HttpPost("login")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<AuthResponse>> Login(LoginCommand command)
    {
        var user = await userManager.FindByEmailAsync(command.Email);
        if (user == null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Não Autorizado",
                Detail = "Credenciais inválidas",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var isValidPassword = await userManager.CheckPasswordAsync(user, command.Password);
        if (!isValidPassword)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Não Autorizado",
                Detail = "Credenciais inválidas",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsAsync(user, roles);
        var token = jwtService.GenerateToken(user.Id, user.Email!, user.FullName, roles, permissions);

        return Ok(new AuthResponse(
            token,
            user.Email!,
            user.FullName,
            jwtService.GetExpirationTime()));
    }

    private async Task<IList<string>> GetUserPermissionsAsync(ApplicationUser user, IList<string> roles)
    {
        // Administrator bypasses permission checks, no need to include permissions in token
        if (roles.Contains(Roles.Administrator))
        {
            return [];
        }

        var claims = await userManager.GetClaimsAsync(user);
        return claims
            .Where(c => c.Type == PermissionClaimType)
            .Select(c => c.Value)
            .Distinct()
            .ToList();
    }
}
