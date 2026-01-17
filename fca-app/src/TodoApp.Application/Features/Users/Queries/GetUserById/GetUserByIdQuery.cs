using MediatR;
using TodoApp.Application.Features.Users.Models;

namespace TodoApp.Application.Features.Users.Queries.GetUserById;

/// <summary>
/// Query para obter um usuário pelo ID
/// </summary>
/// <param name="UserId">ID do usuário</param>
public record GetUserByIdQuery(string UserId) : IRequest<UserDto>;
