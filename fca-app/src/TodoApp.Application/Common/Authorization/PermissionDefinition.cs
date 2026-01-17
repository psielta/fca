namespace TodoApp.Application.Common.Authorization;

/// <summary>
/// Definição detalhada de uma permissão do sistema
/// </summary>
/// <param name="Key">Chave única da permissão (ex: "TodoLists.View")</param>
/// <param name="Module">Módulo ao qual pertence (ex: "TodoLists")</param>
/// <param name="Action">Ação permitida (ex: "View")</param>
/// <param name="Description">Descrição legível da permissão</param>
public record PermissionDefinition(
    string Key,
    string Module,
    string Action,
    string Description);
