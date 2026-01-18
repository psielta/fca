using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Infrastructure.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private const string PermissionClaimType = "permission";
    private const string TenantIdClaimType = "tenant_id";

    public string? UserId => httpContextAccessor.HttpContext?.User?.FindFirstValue(ClaimTypes.NameIdentifier);

    public Guid? TenantId
    {
        get
        {
            var tenantIdClaim = httpContextAccessor.HttpContext?.User?.FindFirstValue(TenantIdClaimType);
            return Guid.TryParse(tenantIdClaim, out var tenantId) ? tenantId : null;
        }
    }

    public bool IsAuthenticated => UserId != null;

    public IReadOnlyList<string> Permissions => httpContextAccessor.HttpContext?.User?.Claims
        .Where(c => c.Type == PermissionClaimType)
        .Select(c => c.Value)
        .ToList() ?? [];

    public IReadOnlyList<string> Roles => httpContextAccessor.HttpContext?.User?.Claims
        .Where(c => c.Type == ClaimTypes.Role)
        .Select(c => c.Value)
        .ToList() ?? [];

    public bool HasPermission(string permission) => Permissions.Contains(permission);

    public bool IsInRole(string role) => Roles.Contains(role);
}
