using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.UpdateUser;

/// <summary>
/// Comando para atualizar um usuário
/// </summary>
/// <param name="Id">ID do usuário (obrigatório)</param>
/// <param name="FullName">Nome completo do usuário (obrigatório)</param>
public record UpdateUserCommand(
    [Required]
    string Id,

    [Required]
    [MaxLength(200)]
    string FullName) : IRequest;
