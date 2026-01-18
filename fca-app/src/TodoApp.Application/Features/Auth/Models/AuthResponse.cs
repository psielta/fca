namespace TodoApp.Application.Features.Auth.Models;

/// <summary>
/// Resposta de autenticação contendo token JWT e dados do usuário
/// </summary>
/// <param name="Token">Token JWT para autenticação nas requisições</param>
/// <param name="Email">Email do usuário autenticado</param>
/// <param name="FullName">Nome completo do usuário</param>
/// <param name="ExpiresAt">Data e hora de expiração do token</param>
/// <param name="Roles">Roles atribuídas ao usuário</param>
/// <param name="Permissions">Permissões do usuário</param>
/// <param name="Tenant">Informações do tenant associado ao usuário</param>
/// <param name="TokenType">Tipo do token (padrão: Bearer)</param>
public record AuthResponse(
    string Token,
    string Email,
    string FullName,
    DateTime ExpiresAt,
    IReadOnlyList<string> Roles,
    IReadOnlyList<string> Permissions,
    TenantInfo Tenant,
    string TokenType = "Bearer");
