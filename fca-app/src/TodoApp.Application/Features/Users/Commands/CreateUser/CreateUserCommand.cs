using System.ComponentModel.DataAnnotations;
using MediatR;

namespace TodoApp.Application.Features.Users.Commands.CreateUser;

/// <summary>
/// Comando para criar um novo usuário
/// </summary>
/// <param name="Email">Email do usuário (obrigatório)</param>
/// <param name="Password">Senha do usuário (obrigatório, mínimo 8 caracteres)</param>
/// <param name="FullName">Nome completo do usuário (obrigatório)</param>
public record CreateUserCommand(
    [Required]
    [EmailAddress]
    string Email,

    [Required]
    [MinLength(8)]
    string Password,

    [Required]
    [MaxLength(200)]
    string FullName) : IRequest<CreateUserResponse>;

/// <summary>
/// Resposta do comando de criação de usuário
/// </summary>
/// <param name="Id">ID do usuário criado</param>
/// <param name="Email">Email do usuário</param>
/// <param name="FullName">Nome completo do usuário</param>
public record CreateUserResponse(string Id, string Email, string FullName);
