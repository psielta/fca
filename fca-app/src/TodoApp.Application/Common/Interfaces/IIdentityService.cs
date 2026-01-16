using TodoApp.Application.Common.Models;

namespace TodoApp.Application.Common.Interfaces;

public interface IIdentityService
{
    Task<(Result Result, string UserId)> CreateUserAsync(string email, string password, string fullName);
}
