namespace TodoApp.Application.Common.Interfaces;

public interface ICurrentUserService
{
    string? UserId { get; }
    Guid? TenantId { get; }
    bool IsAuthenticated { get; }
    IReadOnlyList<string> Permissions { get; }
    IReadOnlyList<string> Roles { get; }
    bool HasPermission(string permission);
    bool IsInRole(string role);
}
