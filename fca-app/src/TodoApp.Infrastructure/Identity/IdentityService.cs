using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Common.Models;

namespace TodoApp.Infrastructure.Identity;

public class IdentityService(
    UserManager<ApplicationUser> userManager) : IIdentityService
{
    private const string PermissionClaimType = "permission";

    public async Task<(Result Result, string UserId)> CreateUserAsync(
        string email, string password, string fullName)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, password);

        return (result.ToApplicationResult(), user.Id);
    }

    public async Task<ApplicationUser?> GetUserByEmailAsync(string email)
    {
        return await userManager.FindByEmailAsync(email);
    }

    public async Task<bool> CheckPasswordAsync(ApplicationUser user, string password)
    {
        return await userManager.CheckPasswordAsync(user, password);
    }

    public async Task<IList<string>> GetUserRolesAsync(ApplicationUser user)
    {
        return await userManager.GetRolesAsync(user);
    }

    public async Task<IList<string>> GetUserPermissionsAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);

        // Administrator gets all permissions implicitly (handled by handler)
        // but we still return an empty list as permissions are checked via role
        if (roles.Contains(Roles.Administrator))
        {
            return [];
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

    public async Task AddPermissionToUserAsync(ApplicationUser user, string permission)
    {
        var existingClaims = await userManager.GetClaimsAsync(user);
        if (!existingClaims.Any(c => c.Type == PermissionClaimType && c.Value == permission))
        {
            await userManager.AddClaimAsync(user, new Claim(PermissionClaimType, permission));
        }
    }

    public async Task RemovePermissionFromUserAsync(ApplicationUser user, string permission)
    {
        var claim = new Claim(PermissionClaimType, permission);
        await userManager.RemoveClaimAsync(user, claim);
    }
}

public static class IdentityResultExtensions
{
    public static Result ToApplicationResult(this IdentityResult result)
    {
        return result.Succeeded
            ? Result.Success()
            : Result.Failure(result.Errors.Select(e => e.Description));
    }
}
