namespace TodoApp.Application.Features.Auth.Models;

/// <summary>
/// Informações do tenant associado ao usuário
/// </summary>
/// <param name="Id">ID único do tenant</param>
/// <param name="Name">Nome do tenant</param>
/// <param name="Slug">Slug único do tenant</param>
public record TenantInfo(Guid Id, string Name, string Slug);
