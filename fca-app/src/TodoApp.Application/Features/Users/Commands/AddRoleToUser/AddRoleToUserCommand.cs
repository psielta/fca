using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.AddRoleToUser;

/// <summary>
/// Comando para adicionar uma role a um usuário
/// </summary>
/// <param name="UserId">ID do usuário</param>
/// <param name="RoleName">Nome da role a ser adicionada</param>
public record AddRoleToUserCommand(
    [Required]
    string UserId,

    [Required]
    string RoleName) : IRequest;
