using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.AddPermissionToUser;

/// <summary>
/// Comando para adicionar uma permissão a um usuário
/// </summary>
/// <param name="UserId">ID do usuário</param>
/// <param name="Permission">Permissão a ser adicionada</param>
public record AddPermissionToUserCommand(
    [Required]
    string UserId,

    [Required]
    string Permission) : IRequest;
