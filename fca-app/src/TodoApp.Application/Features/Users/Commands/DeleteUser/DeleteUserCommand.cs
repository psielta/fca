using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.DeleteUser;

/// <summary>
/// Comando para excluir um usuário
/// </summary>
/// <param name="Id">ID do usuário (obrigatório)</param>
public record DeleteUserCommand(
    [Required]
    string Id) : IRequest;
