namespace TodoApp.Domain.Enums;

/// <summary>
/// Níveis de prioridade para itens de tarefa
/// </summary>
public enum TodoPriority
{
    /// <summary>
    /// Sem prioridade definida
    /// </summary>
    None = 0,

    /// <summary>
    /// Prioridade baixa
    /// </summary>
    Low = 1,

    /// <summary>
    /// Prioridade média
    /// </summary>
    Medium = 2,

    /// <summary>
    /// Prioridade alta
    /// </summary>
    High = 3,

    /// <summary>
    /// Prioridade crítica
    /// </summary>
    Critical = 4
}
