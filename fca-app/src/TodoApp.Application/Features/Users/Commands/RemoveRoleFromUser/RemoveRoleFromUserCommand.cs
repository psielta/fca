using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.RemoveRoleFromUser;

/// <summary>
/// Comando para remover uma role de um usuário
/// </summary>
/// <param name="UserId">ID do usuário</param>
/// <param name="RoleName">Nome da role a ser removida</param>
public record RemoveRoleFromUserCommand(
    [Required]
    string UserId,

    [Required]
    string RoleName) : IRequest;
