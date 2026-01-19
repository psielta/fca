using System.Security.Claims;
using Asp.Versioning;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Domain.Entities;
using TodoApp.Infrastructure.Data;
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
    ApplicationDbContext dbContext,
    IJwtService jwtService) : ControllerBase
{
    private const string PermissionClaimType = "permission";

    /// <summary>
    /// Registra um novo usuário no sistema.
    /// O primeiro usuário registrado se torna Administrator do tenant.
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

        // Resolve tenant (sempre cria novo)
        var tenant = await CreateTenantAsync(command);

        var user = new ApplicationUser
        {
            UserName = command.Email,
            Email = command.Email,
            FullName = command.FullName,
            EmailConfirmed = true,
            TenantId = tenant.Id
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

        // First user in tenant gets Administrator role (always the case for new tenants)
        await userManager.AddToRoleAsync(user, Roles.Administrator);

        // Save all permissions as explicit claims for consistency
        foreach (var permission in Permissions.All)
        {
            await userManager.AddClaimAsync(user, new Claim(PermissionClaimType, permission));
        }

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsAsync(user, roles);
        var token = jwtService.GenerateToken(user.Id, user.Email!, user.FullName, tenant.Id, roles, permissions);
        var tenantInfo = new TenantInfo(tenant.Id, tenant.Name, tenant.Slug);

        return Ok(new AuthResponse(
            token,
            user.Email!,
            user.FullName,
            jwtService.GetExpirationTime(),
            roles.ToList(),
            permissions.ToList(),
            tenantInfo));
    }

    private async Task<Tenant> CreateTenantAsync(RegisterCommand command)
    {
        // Use tenantName if provided, otherwise create automatic name based on user's name
        var tenantName = !string.IsNullOrWhiteSpace(command.TenantName)
            ? command.TenantName
            : $"{command.FullName}'s Workspace";

        var tenant = Tenant.Create(tenantName);

        // Ensure slug is unique
        var baseSlug = tenant.Slug;
        var slugSuffix = 1;
        while (await dbContext.Tenants.AnyAsync(t => t.Slug == tenant.Slug))
        {
            tenant = Tenant.Create(tenantName, $"{baseSlug}-{slugSuffix++}");
        }

        dbContext.Tenants.Add(tenant);
        await dbContext.SaveChangesAsync();

        return tenant;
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
        var user = await userManager.Users
            .Include(u => u.Tenant)
            .FirstOrDefaultAsync(u => u.Email == command.Email);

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
        var token = jwtService.GenerateToken(user.Id, user.Email!, user.FullName, user.TenantId, roles, permissions);
        var tenantInfo = new TenantInfo(user.Tenant.Id, user.Tenant.Name, user.Tenant.Slug);

        return Ok(new AuthResponse(
            token,
            user.Email!,
            user.FullName,
            jwtService.GetExpirationTime(),
            roles.ToList(),
            permissions.ToList(),
            tenantInfo));
    }

    /// <summary>
    /// Retorna informações do usuário autenticado
    /// </summary>
    /// <returns>Dados do usuário atual</returns>
    /// <response code="200">Dados do usuário retornados com sucesso</response>
    /// <response code="401">Usuário não autenticado</response>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(CurrentUserResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<CurrentUserResponse>> GetCurrentUser()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (userId == null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Não Autorizado",
                Detail = "Usuário não autenticado",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var user = await userManager.Users
            .Include(u => u.Tenant)
            .FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Não Autorizado",
                Detail = "Usuário não encontrado",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var roles = await userManager.GetRolesAsync(user);
        var isAdministrator = roles.Contains(Roles.Administrator);
        var permissions = isAdministrator
            ? Permissions.All.ToList()
            : await GetUserPermissionsAsync(user, roles);
        var tenantInfo = new TenantInfo(user.Tenant.Id, user.Tenant.Name, user.Tenant.Slug);

        return Ok(new CurrentUserResponse(
            user.Id,
            user.Email!,
            user.FullName,
            roles.ToList(),
            permissions.ToList(),
            isAdministrator,
            tenantInfo));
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
