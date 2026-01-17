using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using TodoApp.Application.Common.Authorization;

namespace TodoApp.Infrastructure.Identity.Authorization;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private const string PermissionClaimType = "permission";

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        // Administrator role bypasses all permission checks
        if (context.User.IsInRole(Roles.Administrator))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        // Check if user has the required permission claim
        var permissions = context.User.Claims
            .Where(c => c.Type == PermissionClaimType)
            .Select(c => c.Value);

        if (permissions.Contains(requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
