using MediatR;
using TodoApp.Application.Features.Users.Models;

namespace TodoApp.Application.Features.Users.Queries.GetUsers;

/// <summary>
/// Query para obter todos os usuários
/// </summary>
public record GetUsersQuery : IRequest<IReadOnlyList<UserSummaryDto>>;
