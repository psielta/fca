namespace TodoApp.Application.Features.Auth.Models;

/// <summary>
/// Resposta contendo informações do usuário atual autenticado
/// </summary>
/// <param name="UserId">ID único do usuário</param>
/// <param name="Email">Email do usuário</param>
/// <param name="FullName">Nome completo do usuário</param>
/// <param name="Roles">Roles atribuídas ao usuário</param>
/// <param name="Permissions">Permissões do usuário</param>
/// <param name="IsAdministrator">Indica se o usuário é administrador</param>
/// <param name="Tenant">Informações do tenant associado ao usuário</param>
public record CurrentUserResponse(
    string UserId,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    bool IsAdministrator,
    TenantInfo Tenant);
