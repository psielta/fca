using System.Text.Json;
using MediatR;
using TodoApp.Application.Common.Events;

namespace TodoApp.Application.Features.ClientEvents.Queries.GetClientEventExample;

public class GetClientEventExampleQueryHandler : IRequestHandler<GetClientEventExampleQuery, ClientTodoEvent?>
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private static readonly HashSet<string> ValidEventTypes = new(StringComparer.OrdinalIgnoreCase)
    {
        "TodoListCreated",
        "TodoListUpdated",
        "TodoListDeleted",
        "TodoItemCreated",
        "TodoItemUpdated",
        "TodoItemCompleted",
        "TodoItemDeleted"
    };

    public Task<ClientTodoEvent?> Handle(GetClientEventExampleQuery request, CancellationToken ct)
    {
        if (!ValidEventTypes.Contains(request.EventType))
        {
            return Task.FromResult<ClientTodoEvent?>(null);
        }

        var normalizedEventType = ValidEventTypes.First(e =>
            e.Equals(request.EventType, StringComparison.OrdinalIgnoreCase));

        var example = CreateExample(normalizedEventType);
        return Task.FromResult<ClientTodoEvent?>(example);
    }

    private static ClientTodoEvent CreateExample(string eventType)
    {
        var payload = eventType.StartsWith("TodoList")
            ? CreateTodoListPayload()
            : CreateTodoItemPayload();

        return new ClientTodoEvent
        {
            EventId = Guid.Parse("550e8400-e29b-41d4-a716-446655440000"),
            EntityId = Guid.Parse("7c9e6679-7425-40de-944b-e07fc1f90ae7"),
            EventType = eventType,
            UserId = "user-123",
            TenantId = Guid.Parse("3fa85f64-5717-4562-b3fc-2c963f66afa6"),
            ClientId = Guid.Parse("9b1deb4d-3b7d-4bad-9bdd-2b0d7b3dcb6d"),
            LocalSequence = 1,
            ClientTimestamp = new DateTimeOffset(2026, 1, 18, 12, 30, 0, TimeSpan.Zero),
            Payload = payload
        };
    }

    private static string CreateTodoListPayload()
    {
        var payload = new
        {
            title = "Minha Lista",
            description = "Descrição da lista"
        };
        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    private static string CreateTodoItemPayload()
    {
        var payload = new
        {
            title = "Minha Tarefa",
            description = "Descrição da tarefa",
            dueDate = "2026-01-20T00:00:00Z",
            priority = "Medium",
            todoListId = "3fa85f64-5717-4562-b3fc-2c963f66afa6",
            isCompleted = false
        };
        return JsonSerializer.Serialize(payload, JsonOptions);
    }
}
