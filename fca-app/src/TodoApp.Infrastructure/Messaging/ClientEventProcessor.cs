using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TodoApp.Application.Common.Events;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.ClientEvents.Payloads;
using TodoApp.Domain.Entities;

namespace TodoApp.Infrastructure.Messaging;

public class ClientEventProcessor(
    IApplicationDbContext context,
    ILogger<ClientEventProcessor> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: true) }
    };

    public async Task ProcessAsync(string messageJson, CancellationToken ct)
    {
        ClientTodoEvent? clientEvent;
        try
        {
            clientEvent = JsonSerializer.Deserialize<ClientTodoEvent>(messageJson, JsonOptions);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to deserialize client event: {Message}", messageJson);
            return;
        }

        if (clientEvent == null)
        {
            logger.LogWarning("Received null client event");
            return;
        }

        // 1. Check idempotency
        var alreadyProcessed = await context.ProcessedClientEvents
            .AnyAsync(e => e.EventId == clientEvent.EventId, ct);

        if (alreadyProcessed)
        {
            logger.LogDebug("Event {EventId} already processed, skipping", clientEvent.EventId);
            return;
        }

        // 2. Set context for origin (used by the outbox interceptor)
        ClientEventContext.Current = new ClientEventOrigin(
            clientEvent.ClientId,
            clientEvent.EventId);

        try
        {
            // 3. Process by event type
            var handled = await (clientEvent.EventType switch
            {
                "TodoListCreated" => HandleTodoListCreated(clientEvent, ct),
                "TodoListUpdated" => HandleTodoListUpdated(clientEvent, ct),
                "TodoListDeleted" => HandleTodoListDeleted(clientEvent, ct),
                "TodoItemCreated" => HandleTodoItemCreated(clientEvent, ct),
                "TodoItemUpdated" => HandleTodoItemUpdated(clientEvent, ct),
                "TodoItemCompleted" => HandleTodoItemCompleted(clientEvent, ct),
                "TodoItemDeleted" => HandleTodoItemDeleted(clientEvent, ct),
                _ => HandleUnknownEvent(clientEvent)
            });

            if (!handled)
            {
                logger.LogWarning(
                    "Event {EventId} of type {EventType} was not handled",
                    clientEvent.EventId,
                    clientEvent.EventType);
                return;
            }

            // 4. Mark as processed
            context.ProcessedClientEvents.Add(new ProcessedClientEvent
            {
                EventId = clientEvent.EventId,
                ClientId = clientEvent.ClientId,
                TenantId = clientEvent.TenantId,
                EventType = clientEvent.EventType,
                ProcessedAt = DateTime.UtcNow
            });

            // 5. Save (triggers domain events → outbox with origin)
            await context.SaveChangesAsync(ct);

            logger.LogInformation(
                "Successfully processed client event {EventId} of type {EventType}",
                clientEvent.EventId,
                clientEvent.EventType);
        }
        finally
        {
            ClientEventContext.Current = null;
        }
    }

    private async Task<bool> HandleTodoListCreated(ClientTodoEvent evt, CancellationToken ct)
    {
        var payload = DeserializePayload<TodoListPayload>(evt.Payload);
        if (payload == null) return false;

        // Check if already exists (conflict resolution)
        var existing = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing != null)
        {
            // Already exists - apply last-write-wins
            if (existing.UpdatedAt >= evt.ClientTimestamp.UtcDateTime)
            {
                logger.LogDebug(
                    "TodoList {Id} already exists with newer version, skipping",
                    evt.EntityId);
                return true;
            }

            // Verify tenant ownership before update
            if (existing.TenantId != evt.TenantId)
            {
                logger.LogWarning(
                    "TodoList {Id} belongs to different tenant, skipping update",
                    evt.EntityId);
                return false;
            }

            // Update with client data
            existing.Update(payload.Title, payload.Description);
            return true;
        }

        // Create new TodoList
        var todoList = TodoList.Create(payload.Title, payload.Description, evt.UserId);

        // Set the ID from the client to maintain consistency
        SetEntityId(todoList, evt.EntityId);
        SetEntityTenantId(todoList, evt.TenantId);

        context.TodoLists.Add(todoList);
        return true;
    }

    private async Task<bool> HandleTodoListUpdated(ClientTodoEvent evt, CancellationToken ct)
    {
        var payload = DeserializePayload<TodoListPayload>(evt.Payload);
        if (payload == null) return false;

        var existing = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing == null)
        {
            logger.LogWarning("TodoList {Id} not found for update", evt.EntityId);
            return false;
        }

        // Verify tenant ownership
        if (existing.TenantId != evt.TenantId)
        {
            logger.LogWarning(
                "TodoList {Id} belongs to different tenant, rejecting update",
                evt.EntityId);
            return false;
        }

        // Last-write-wins conflict resolution
        if (existing.UpdatedAt >= evt.ClientTimestamp.UtcDateTime)
        {
            logger.LogDebug(
                "TodoList {Id} has newer version on server, skipping update",
                evt.EntityId);
            return true;
        }

        existing.Update(payload.Title, payload.Description);
        return true;
    }

    private async Task<bool> HandleTodoListDeleted(ClientTodoEvent evt, CancellationToken ct)
    {
        var existing = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing == null)
        {
            logger.LogDebug("TodoList {Id} not found for deletion (already deleted?)", evt.EntityId);
            return true;
        }

        // Verify tenant ownership
        if (existing.TenantId != evt.TenantId)
        {
            logger.LogWarning(
                "TodoList {Id} belongs to different tenant, rejecting deletion",
                evt.EntityId);
            return false;
        }

        if (existing.IsDeleted)
        {
            logger.LogDebug("TodoList {Id} already deleted", evt.EntityId);
            return true;
        }

        existing.SoftDelete(evt.UserId);
        return true;
    }

    private async Task<bool> HandleTodoItemCreated(ClientTodoEvent evt, CancellationToken ct)
    {
        var payload = DeserializePayload<TodoItemPayload>(evt.Payload);
        if (payload == null) return false;

        // Check if already exists (conflict resolution)
        var existing = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing != null)
        {
            // Already exists - apply last-write-wins
            if (existing.UpdatedAt >= evt.ClientTimestamp.UtcDateTime)
            {
                logger.LogDebug(
                    "TodoItem {Id} already exists with newer version, skipping",
                    evt.EntityId);
                return true;
            }

            // Verify tenant ownership before update
            if (existing.TenantId != evt.TenantId)
            {
                logger.LogWarning(
                    "TodoItem {Id} belongs to different tenant, skipping update",
                    evt.EntityId);
                return false;
            }

            // Update with client data
            existing.Update(payload.Title, payload.Description, payload.DueDate, payload.Priority);
            return true;
        }

        // Verify the TodoList exists AND belongs to the same tenant
        var todoList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == payload.TodoListId, ct);

        if (todoList == null)
        {
            logger.LogWarning(
                "TodoList {TodoListId} not found when creating TodoItem {ItemId}",
                payload.TodoListId,
                evt.EntityId);
            return false;
        }

        // Verify tenant isolation - TodoList must belong to the same tenant as the event
        if (todoList.TenantId != evt.TenantId)
        {
            logger.LogWarning(
                "TodoList {TodoListId} belongs to tenant {ListTenantId}, but event is for tenant {EventTenantId}. Rejecting.",
                payload.TodoListId,
                todoList.TenantId,
                evt.TenantId);
            return false;
        }

        // Create new TodoItem
        var todoItem = TodoItem.Create(
            payload.Title,
            payload.Description,
            payload.DueDate,
            payload.Priority,
            payload.TodoListId);

        // Set the ID from the client to maintain consistency
        SetEntityId(todoItem, evt.EntityId);
        SetEntityTenantId(todoItem, evt.TenantId);

        context.TodoItems.Add(todoItem);
        return true;
    }

    private async Task<bool> HandleTodoItemUpdated(ClientTodoEvent evt, CancellationToken ct)
    {
        var payload = DeserializePayload<TodoItemPayload>(evt.Payload);
        if (payload == null) return false;

        var existing = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing == null)
        {
            logger.LogWarning("TodoItem {Id} not found for update", evt.EntityId);
            return false;
        }

        // Verify tenant ownership
        if (existing.TenantId != evt.TenantId)
        {
            logger.LogWarning(
                "TodoItem {Id} belongs to different tenant, rejecting update",
                evt.EntityId);
            return false;
        }

        // Last-write-wins conflict resolution
        if (existing.UpdatedAt >= evt.ClientTimestamp.UtcDateTime)
        {
            logger.LogDebug(
                "TodoItem {Id} has newer version on server, skipping update",
                evt.EntityId);
            return true;
        }

        existing.Update(payload.Title, payload.Description, payload.DueDate, payload.Priority);
        return true;
    }

    private async Task<bool> HandleTodoItemCompleted(ClientTodoEvent evt, CancellationToken ct)
    {
        var existing = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing == null)
        {
            logger.LogWarning("TodoItem {Id} not found for completion", evt.EntityId);
            return false;
        }

        // Verify tenant ownership
        if (existing.TenantId != evt.TenantId)
        {
            logger.LogWarning(
                "TodoItem {Id} belongs to different tenant, rejecting completion",
                evt.EntityId);
            return false;
        }

        // Complete or uncomplete based on payload
        var payload = DeserializePayload<TodoItemPayload>(evt.Payload);
        if (payload?.IsCompleted == true)
        {
            existing.Complete();
        }
        else
        {
            existing.Uncomplete();
        }

        return true;
    }

    private async Task<bool> HandleTodoItemDeleted(ClientTodoEvent evt, CancellationToken ct)
    {
        var existing = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == evt.EntityId, ct);

        if (existing == null)
        {
            logger.LogDebug("TodoItem {Id} not found for deletion (already deleted?)", evt.EntityId);
            return true;
        }

        // Verify tenant ownership
        if (existing.TenantId != evt.TenantId)
        {
            logger.LogWarning(
                "TodoItem {Id} belongs to different tenant, rejecting deletion",
                evt.EntityId);
            return false;
        }

        if (existing.IsDeleted)
        {
            logger.LogDebug("TodoItem {Id} already deleted", evt.EntityId);
            return true;
        }

        existing.SoftDelete(evt.UserId);
        return true;
    }

    private Task<bool> HandleUnknownEvent(ClientTodoEvent evt)
    {
        logger.LogWarning("Unknown event type: {EventType}", evt.EventType);
        return Task.FromResult(false);
    }

    private T? DeserializePayload<T>(string payload) where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(payload, JsonOptions);
        }
        catch (JsonException ex)
        {
            logger.LogError(ex, "Failed to deserialize payload as {Type}: {Payload}", typeof(T).Name, payload);
            return null;
        }
    }

    private static void SetEntityId(object entity, Guid id)
    {
        var property = entity.GetType().GetProperty("Id");
        property?.SetValue(entity, id);
    }

    private static void SetEntityTenantId(object entity, Guid tenantId)
    {
        var property = entity.GetType().GetProperty("TenantId");
        property?.SetValue(entity, tenantId);
    }
}
