namespace TodoApp.Application.Features.Users.Models;

/// <summary>
/// DTO resumido de usuário para listagens
/// </summary>
/// <param name="Id">Identificador único do usuário</param>
/// <param name="Email">Email do usuário</param>
/// <param name="FullName">Nome completo do usuário</param>
public record UserSummaryDto(string Id, string Email, string FullName);
