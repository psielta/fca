using MediatR;

namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventSchema;

public class GetClientEventSchemaQueryHandler : IRequestHandler<GetClientEventSchemaQuery, ClientEventSchemaDto>
{
    public Task<ClientEventSchemaDto> Handle(GetClientEventSchemaQuery request, CancellationToken ct)
    {
        var schema = new ClientEventSchemaDto
        {
            Envelope = new EnvelopeSchemaDto
            {
                EventId = new FieldDescriptionDto("guid", "Identificador único do evento (para idempotência)"),
                EntityId = new FieldDescriptionDto("guid", "ID da entidade (TodoList ou TodoItem)"),
                EventType = new FieldDescriptionDto("string", "Tipo do evento (ver eventTypes)"),
                UserId = new FieldDescriptionDto("string", "ID do usuário que executou a ação"),
                TenantId = new FieldDescriptionDto("guid", "ID do tenant"),
                ClientId = new FieldDescriptionDto("guid", "UUID do dispositivo cliente"),
                LocalSequence = new FieldDescriptionDto("long", "Sequência local no dispositivo"),
                ClientTimestamp = new FieldDescriptionDto("datetime", "Timestamp ISO 8601 (para conflitos)"),
                Payload = new FieldDescriptionDto("string", "JSON serializado do payload específico")
            },
            Payloads = new PayloadSchemasDto
            {
                TodoList = new Dictionary<string, FieldDescriptionDto>
                {
                    ["title"] = new FieldDescriptionDto("string", "Título da lista"),
                    ["description"] = new FieldDescriptionDto("string?", "Descrição opcional", Required: false)
                },
                TodoItem = new Dictionary<string, FieldDescriptionDto>
                {
                    ["title"] = new FieldDescriptionDto("string", "Título do item"),
                    ["description"] = new FieldDescriptionDto("string?", "Descrição opcional", Required: false),
                    ["dueDate"] = new FieldDescriptionDto("datetime?", "Data de vencimento", Required: false),
                    ["priority"] = new FieldDescriptionDto("string", "Low | Medium | High | Critical"),
                    ["todoListId"] = new FieldDescriptionDto("guid", "ID da lista pai"),
                    ["isCompleted"] = new FieldDescriptionDto("boolean", "Status de conclusão")
                }
            }
        };

        return Task.FromResult(schema);
    }
}
