using MediatR;

namespace TodoApp.Application.Features.Users.Queries.GetUserPermissions;

/// <summary>
/// Query para obter as permissões de um usuário
/// </summary>
/// <param name="UserId">ID do usuário</param>
public record GetUserPermissionsQuery(string UserId) : IRequest<IReadOnlyList<string>>;
