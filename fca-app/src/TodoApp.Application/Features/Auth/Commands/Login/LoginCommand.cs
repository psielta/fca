using System.ComponentModel.DataAnnotations;
using MediatR;
using TodoApp.Application.Features.Auth.Models;

namespace TodoApp.Application.Features.Auth.Commands.Login;

/// <summary>
/// Comando para autenticar um usuário existente
/// </summary>
/// <param name="Email">Email do usuário</param>
/// <param name="Password">Senha do usuário</param>
public record LoginCommand(
    [property: Required]
    [property: EmailAddress]
    string Email,

    [property: Required]
    string Password) : IRequest<AuthResponse>;
