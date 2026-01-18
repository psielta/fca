using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.Users.Models;

namespace TodoApp.Infrastructure.Identity;

public class UserManagementService(
    UserManager<ApplicationUser> userManager,
    ICurrentUserService currentUserService) : IUserManagementService
{
    private const string PermissionClaimType = "permission";

    public async Task<IReadOnlyList<UserSummaryDto>> GetAllUsersAsync(CancellationToken ct = default)
    {
        var tenantId = currentUserService.TenantId;

        var query = userManager.Users.AsQueryable();

        // Filter by tenant if current user has a tenant
        if (tenantId.HasValue)
        {
            query = query.Where(u => u.TenantId == tenantId.Value);
        }

        var users = await query
            .OrderBy(u => u.FullName)
            .ToListAsync(ct);

        var result = new List<UserSummaryDto>();

        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var permissions = await GetUserPermissionsInternalAsync(user, roles);

            result.Add(new UserSummaryDto(
                user.Id,
                user.Email!,
                user.FullName,
                roles.ToList(),
                permissions));
        }

        return result;
    }

    public async Task<UserDto?> GetUserByIdAsync(string userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId);
        if (user == null)
            return null;

        // Verify user belongs to the same tenant
        var tenantId = currentUserService.TenantId;
        if (tenantId.HasValue && user.TenantId != tenantId.Value)
            return null;

        var roles = await userManager.GetRolesAsync(user);
        var permissions = await GetUserPermissionsInternalAsync(user, roles);

        return new UserDto(
            user.Id,
            user.Email!,
            user.FullName,
            roles.ToList(),
            permissions);
    }

    public async Task<string> CreateUserAsync(string email, string password, string fullName, CancellationToken ct = default)
    {
        var existingUser = await userManager.FindByEmailAsync(email);
        if (existingUser != null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Email", ["Email já está em uso."] }
            });
        }

        // Get current user's tenant - new users are created in the same tenant
        var tenantId = currentUserService.TenantId
            ?? throw new ValidationException(new Dictionary<string, string[]>
            {
                { "TenantId", ["Não é possível criar usuário sem estar associado a um tenant."] }
            });

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true,
            TenantId = tenantId
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            var errors = result.Errors
                .GroupBy(e => e.Code.Contains("Password") ? "Password" : "Email")
                .ToDictionary(g => g.Key, g => g.Select(e => e.Description).ToArray());

            throw new ValidationException(errors);
        }

        // Add default User role
        await userManager.AddToRoleAsync(user, Roles.User);

        return user.Id;
    }

    public async Task UpdateUserAsync(string userId, string fullName, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        user.FullName = fullName;
        var result = await userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "FullName", result.Errors.Select(e => e.Description).ToArray() }
            });
        }
    }

    public async Task DeleteUserAsync(string userId, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        // Prevent self-deletion
        if (userId == currentUserService.UserId)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Id", ["Não é possível excluir a si mesmo."] }
            });
        }

        // Prevent deletion of last admin in tenant
        var isAdmin = await userManager.IsInRoleAsync(user, Roles.Administrator);
        if (isAdmin)
        {
            var adminUsers = await userManager.GetUsersInRoleAsync(Roles.Administrator);
            var tenantAdminCount = adminUsers.Count(u => u.TenantId == user.TenantId);
            if (tenantAdminCount <= 1)
            {
                throw new ValidationException(new Dictionary<string, string[]>
                {
                    { "Id", ["Não é possível excluir o último administrador do tenant."] }
                });
            }
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Id", result.Errors.Select(e => e.Description).ToArray() }
            });
        }
    }

    public async Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        var roles = await userManager.GetRolesAsync(user);
        return roles.ToList();
    }

    public async Task AddRoleToUserAsync(string userId, string roleName, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        // Validate role exists
        if (!Roles.All.Contains(roleName))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "RoleName", [$"Role '{roleName}' não existe. Roles válidas: {string.Join(", ", Roles.All)}"] }
            });
        }

        var isInRole = await userManager.IsInRoleAsync(user, roleName);
        if (isInRole)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "RoleName", [$"Usuário já possui a role '{roleName}'."] }
            });
        }

        var result = await userManager.AddToRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "RoleName", result.Errors.Select(e => e.Description).ToArray() }
            });
        }
    }

    public async Task RemoveRoleFromUserAsync(string userId, string roleName, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        var isInRole = await userManager.IsInRoleAsync(user, roleName);
        if (!isInRole)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "RoleName", [$"Usuário não possui a role '{roleName}'."] }
            });
        }

        // Prevent removing last admin role in tenant
        if (roleName == Roles.Administrator)
        {
            var adminUsers = await userManager.GetUsersInRoleAsync(Roles.Administrator);
            var tenantAdminCount = adminUsers.Count(u => u.TenantId == user.TenantId);
            if (tenantAdminCount <= 1)
            {
                throw new ValidationException(new Dictionary<string, string[]>
                {
                    { "RoleName", ["Não é possível remover a role de administrador do último administrador do tenant."] }
                });
            }
        }

        var result = await userManager.RemoveFromRoleAsync(user, roleName);
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "RoleName", result.Errors.Select(e => e.Description).ToArray() }
            });
        }
    }

    public async Task<IReadOnlyList<string>> GetUserPermissionsAsync(string userId, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        var roles = await userManager.GetRolesAsync(user);
        return await GetUserPermissionsInternalAsync(user, roles);
    }

    public async Task AddPermissionToUserAsync(string userId, string permission, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        // Validate permission exists
        if (!Permissions.All.Contains(permission))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Permission", [$"Permissão '{permission}' não existe. Permissões válidas: {string.Join(", ", Permissions.All)}"] }
            });
        }

        var claims = await userManager.GetClaimsAsync(user);
        if (claims.Any(c => c.Type == PermissionClaimType && c.Value == permission))
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Permission", [$"Usuário já possui a permissão '{permission}'."] }
            });
        }

        var result = await userManager.AddClaimAsync(user, new Claim(PermissionClaimType, permission));
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Permission", result.Errors.Select(e => e.Description).ToArray() }
            });
        }
    }

    public async Task RemovePermissionFromUserAsync(string userId, string permission, CancellationToken ct = default)
    {
        var user = await GetUserInTenantAsync(userId);

        var claims = await userManager.GetClaimsAsync(user);
        var claim = claims.FirstOrDefault(c => c.Type == PermissionClaimType && c.Value == permission);

        if (claim == null)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Permission", [$"Usuário não possui a permissão '{permission}'."] }
            });
        }

        var result = await userManager.RemoveClaimAsync(user, claim);
        if (!result.Succeeded)
        {
            throw new ValidationException(new Dictionary<string, string[]>
            {
                { "Permission", result.Errors.Select(e => e.Description).ToArray() }
            });
        }
    }

    private async Task<IReadOnlyList<string>> GetUserPermissionsInternalAsync(ApplicationUser user, IList<string> roles)
    {
        // Administrator gets all permissions implicitly
        if (roles.Contains(Roles.Administrator))
        {
            return Permissions.All.ToList();
        }

        // Get permissions from user claims
        var claims = await userManager.GetClaimsAsync(user);
        var permissions = claims
            .Where(c => c.Type == PermissionClaimType)
            .Select(c => c.Value)
            .Distinct()
            .ToList();

        // If user has no specific permissions, assign default permissions for their roles
        if (permissions.Count == 0)
        {
            foreach (var role in roles)
            {
                var defaultPermissions = Roles.GetDefaultPermissions(role);
                permissions.AddRange(defaultPermissions);
            }
        }

        return permissions.Distinct().ToList();
    }

    /// <summary>
    /// Gets a user by ID and validates they belong to the current user's tenant
    /// </summary>
    private async Task<ApplicationUser> GetUserInTenantAsync(string userId)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User", userId);

        // Verify user belongs to the same tenant
        var tenantId = currentUserService.TenantId;
        if (tenantId.HasValue && user.TenantId != tenantId.Value)
        {
            throw new NotFoundException("User", userId);
        }

        return user;
    }
}
