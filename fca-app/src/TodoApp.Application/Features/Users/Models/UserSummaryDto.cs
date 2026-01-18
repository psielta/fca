namespace TodoApp.Application.Features.Users.Models;

/// <summary>
/// DTO resumido de usuário para listagens
/// </summary>
/// <param name="Id">Identificador único do usuário</param>
/// <param name="Email">Email do usuário</param>
/// <param name="FullName">Nome completo do usuário</param>
/// <param name="Roles">Lista de roles atribuídas ao usuário</param>
/// <param name="Permissions">Lista de permissões do usuário</param>
public record UserSummaryDto(
    string Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions);
