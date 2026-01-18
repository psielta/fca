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
    /// Registra um novo usuário no sistema
    /// </summary>
    /// <param name="command">Dados do usuário para registro</param>
    /// <returns>Token JWT e informações do usuário</returns>
    /// <response code="200">Usuário registrado com sucesso</response>
    /// <response code="400">Email já está em uso ou dados inválidos</response>
    /// <response code="422">Tenant especificado não encontrado</response>
    [HttpPost("register")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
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

        // Resolve tenant
        var (tenant, isFirstUserInTenant) = await ResolveTenantAsync(command);

        if (tenant == null)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Title = "Tenant não encontrado",
                Detail = $"Tenant com slug '{command.TenantSlug}' não foi encontrado",
                Status = StatusCodes.Status422UnprocessableEntity
            });
        }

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

        // First user in tenant gets Administrator role
        if (isFirstUserInTenant)
        {
            await userManager.AddToRoleAsync(user, Roles.Administrator);
        }
        else
        {
            // Subsequent users get User role with default permissions
            await userManager.AddToRoleAsync(user, Roles.User);
            var defaultPermissions = Roles.GetDefaultPermissions(Roles.User);
            foreach (var permission in defaultPermissions)
            {
                await userManager.AddClaimAsync(user, new Claim(PermissionClaimType, permission));
            }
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

    private async Task<(Tenant? Tenant, bool IsFirstUserInTenant)> ResolveTenantAsync(RegisterCommand command)
    {
        Tenant? tenant;
        bool isFirstUserInTenant;

        // If tenantSlug is provided, try to join existing tenant
        if (!string.IsNullOrWhiteSpace(command.TenantSlug))
        {
            tenant = await dbContext.Tenants
                .FirstOrDefaultAsync(t => t.Slug == command.TenantSlug.ToLowerInvariant() && t.IsActive);

            if (tenant == null)
            {
                return (null, false);
            }

            isFirstUserInTenant = !await userManager.Users.AnyAsync(u => u.TenantId == tenant.Id);
            return (tenant, isFirstUserInTenant);
        }

        // If tenantName is provided, create new tenant with that name
        if (!string.IsNullOrWhiteSpace(command.TenantName))
        {
            tenant = Tenant.Create(command.TenantName);

            // Ensure slug is unique
            var baseSlug = tenant.Slug;
            var slugSuffix = 1;
            while (await dbContext.Tenants.AnyAsync(t => t.Slug == tenant.Slug))
            {
                tenant = Tenant.Create(command.TenantName, $"{baseSlug}-{slugSuffix++}");
            }

            dbContext.Tenants.Add(tenant);
            await dbContext.SaveChangesAsync();

            return (tenant, true); // New tenant, so first user
        }

        // No tenant info provided - create automatic tenant based on user's name
        var autoTenantName = $"{command.FullName}'s Workspace";
        tenant = Tenant.Create(autoTenantName);

        // Ensure slug is unique
        var autoBaseSlug = tenant.Slug;
        var autoSlugSuffix = 1;
        while (await dbContext.Tenants.AnyAsync(t => t.Slug == tenant.Slug))
        {
            tenant = Tenant.Create(autoTenantName, $"{autoBaseSlug}-{autoSlugSuffix++}");
        }

        dbContext.Tenants.Add(tenant);
        await dbContext.SaveChangesAsync();

        return (tenant, true); // New tenant, so first user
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
