using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.RemovePermissionFromUser;

/// <summary>
/// Comando para remover uma permissão de um usuário
/// </summary>
/// <param name="UserId">ID do usuário</param>
/// <param name="Permission">Permissão a ser removida</param>
public record RemovePermissionFromUserCommand(
    [Required]
    string UserId,

    [Required]
    string Permission) : IRequest;
