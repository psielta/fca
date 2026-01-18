namespace TodoApp.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateToken(string userId, string email, string fullName, Guid tenantId, IList<string> roles, IList<string> permissions);
    DateTime GetExpirationTime();
}
