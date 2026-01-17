using TodoApp.Application.Features.Users.Models;

namespace TodoApp.Application.Common.Interfaces;

/// <summary>
/// Serviço para gerenciamento de usuários
/// </summary>
public interface IUserManagementService
{
    /// <summary>
    /// Obtém todos os usuários
    /// </summary>
    Task<IReadOnlyList<UserSummaryDto>> GetAllUsersAsync(CancellationToken ct = default);

    /// <summary>
    /// Obtém um usuário pelo ID
    /// </summary>
    Task<UserDto?> GetUserByIdAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Cria um novo usuário
    /// </summary>
    Task<string> CreateUserAsync(string email, string password, string fullName, CancellationToken ct = default);

    /// <summary>
    /// Atualiza o nome de um usuário
    /// </summary>
    Task UpdateUserAsync(string userId, string fullName, CancellationToken ct = default);

    /// <summary>
    /// Exclui um usuário
    /// </summary>
    Task DeleteUserAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Obtém as roles de um usuário
    /// </summary>
    Task<IReadOnlyList<string>> GetUserRolesAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Adiciona uma role a um usuário
    /// </summary>
    Task AddRoleToUserAsync(string userId, string roleName, CancellationToken ct = default);

    /// <summary>
    /// Remove uma role de um usuário
    /// </summary>
    Task RemoveRoleFromUserAsync(string userId, string roleName, CancellationToken ct = default);

    /// <summary>
    /// Obtém as permissões de um usuário
    /// </summary>
    Task<IReadOnlyList<string>> GetUserPermissionsAsync(string userId, CancellationToken ct = default);

    /// <summary>
    /// Adiciona uma permissão a um usuário
    /// </summary>
    Task AddPermissionToUserAsync(string userId, string permission, CancellationToken ct = default);

    /// <summary>
    /// Remove uma permissão de um usuário
    /// </summary>
    Task RemovePermissionFromUserAsync(string userId, string permission, CancellationToken ct = default);
}
