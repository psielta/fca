namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventTypes;

/// <summary>
/// Tipos de eventos de cliente aceitos pelo sistema.
/// </summary>
public record ClientEventTypesDto
{
    /// <summary>
    /// Lista de tipos de eventos aceitos.
    /// </summary>
    public required IReadOnlyList<EventTypeDescriptionDto> EventTypes { get; init; }

    /// <summary>
    /// Valores válidos para prioridade de TodoItem.
    /// </summary>
    public required IReadOnlyList<string> Priorities { get; init; }

    /// <summary>
    /// Padrão do tópico Kafka para eventos de cliente.
    /// </summary>
    public required string TopicPattern { get; init; }
}

/// <summary>
/// Descrição de um tipo de evento.
/// </summary>
/// <param name="Type">Nome do tipo de evento</param>
/// <param name="Description">Descrição do que o evento faz</param>
/// <param name="PayloadType">Tipo de payload esperado (todoList ou todoItem)</param>
/// <param name="EntityIdDescription">Descrição do EntityId para este tipo de evento</param>
public record EventTypeDescriptionDto(
    string Type,
    string Description,
    string PayloadType,
    string EntityIdDescription);
