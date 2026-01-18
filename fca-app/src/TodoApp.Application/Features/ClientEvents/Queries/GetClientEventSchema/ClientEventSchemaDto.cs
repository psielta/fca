namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventSchema;

/// <summary>
/// Schema completo dos eventos de cliente.
/// </summary>
public record ClientEventSchemaDto
{
    /// <summary>
    /// Estrutura do envelope do evento.
    /// </summary>
    public required EnvelopeSchemaDto Envelope { get; init; }

    /// <summary>
    /// Schemas dos payloads por tipo de entidade.
    /// </summary>
    public required PayloadSchemasDto Payloads { get; init; }
}

/// <summary>
/// Schema do envelope do evento de cliente.
/// </summary>
public record EnvelopeSchemaDto
{
    public required FieldDescriptionDto EventId { get; init; }
    public required FieldDescriptionDto EntityId { get; init; }
    public required FieldDescriptionDto EventType { get; init; }
    public required FieldDescriptionDto UserId { get; init; }
    public required FieldDescriptionDto TenantId { get; init; }
    public required FieldDescriptionDto ClientId { get; init; }
    public required FieldDescriptionDto LocalSequence { get; init; }
    public required FieldDescriptionDto ClientTimestamp { get; init; }
    public required FieldDescriptionDto Payload { get; init; }
}

/// <summary>
/// Descrição de um campo do schema.
/// </summary>
/// <param name="Type">Tipo do campo (e.g., "guid", "string", "long")</param>
/// <param name="Description">Descrição do campo</param>
/// <param name="Required">Indica se o campo é obrigatório</param>
public record FieldDescriptionDto(string Type, string Description, bool Required = true);

/// <summary>
/// Schemas dos payloads por tipo de entidade.
/// </summary>
public record PayloadSchemasDto
{
    /// <summary>
    /// Schema do payload para eventos de TodoList.
    /// </summary>
    public required Dictionary<string, FieldDescriptionDto> TodoList { get; init; }

    /// <summary>
    /// Schema do payload para eventos de TodoItem.
    /// </summary>
    public required Dictionary<string, FieldDescriptionDto> TodoItem { get; init; }
}
