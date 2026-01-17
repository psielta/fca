namespace TodoApp.Application.Common.Interfaces;

public interface IJwtService
{
    string GenerateToken(string userId, string email, string fullName, IList<string> roles, IList<string> permissions);
    DateTime GetExpirationTime();
}
