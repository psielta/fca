using System.ComponentModel.DataAnnotations;
using MediatR;
using TodoApp.Application.Features.Auth.Models;

namespace TodoApp.Application.Features.Auth.Commands.Register;

/// <summary>
/// Comando para registrar um novo usuário
/// </summary>
/// <param name="Email">Email do usuário (deve ser único no sistema)</param>
/// <param name="Password">Senha do usuário (mínimo 8 caracteres, com maiúscula, minúscula e número)</param>
/// <param name="FullName">Nome completo do usuário</param>
public record RegisterCommand(
    [Required]
    [EmailAddress]
    string Email,

    [Required]
    [MinLength(8)]
    string Password,

    [Required]
    string FullName) : IRequest<AuthResponse>;
