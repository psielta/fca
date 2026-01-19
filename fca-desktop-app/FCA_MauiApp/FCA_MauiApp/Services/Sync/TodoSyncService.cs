using System.Text.Json;
using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using FCA_MauiApp.Models.Events;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FCA_MauiApp.Services.Sync;

/// <summary>
/// Service responsible for processing Kafka events and syncing todos to local SQLite database.
/// </summary>
public class TodoSyncService : ITodoSyncService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly ILogger<TodoSyncService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    public TodoSyncService(
        IDbContextFactory<AppDbContext> dbContextFactory,
        ILogger<TodoSyncService> logger)
    {
        _dbContextFactory = dbContextFactory;
        _logger = logger;
    }

    public async Task<bool> ProcessEventAsync(string eventJson)
    {
        try
        {
            var baseEvent = JsonSerializer.Deserialize<IntegrationEventBase>(eventJson, JsonOptions);
            if (baseEvent == null)
            {
                _logger.LogWarning("Failed to deserialize event base: {EventJson}", eventJson);
                return false;
            }

            await using var db = await _dbContextFactory.CreateDbContextAsync();

            // Deduplication check
            if (await db.ProcessedEvents.AnyAsync(e => e.EventId == baseEvent.EventId))
            {
                _logger.LogDebug("Event {EventId} already processed, skipping", baseEvent.EventId);
                return false;
            }

            // Process by event type
            var processed = baseEvent.EventType switch
            {
                nameof(TodoListCreatedIntegrationEvent) => await HandleTodoListCreatedAsync(eventJson, db),
                nameof(TodoListUpdatedIntegrationEvent) => await HandleTodoListUpdatedAsync(eventJson, db),
                nameof(TodoListDeletedIntegrationEvent) => await HandleTodoListDeletedAsync(eventJson, db),
                nameof(TodoItemCreatedIntegrationEvent) => await HandleTodoItemCreatedAsync(eventJson, db),
                nameof(TodoItemUpdatedIntegrationEvent) => await HandleTodoItemUpdatedAsync(eventJson, db),
                nameof(TodoItemCompletedIntegrationEvent) => await HandleTodoItemCompletedAsync(eventJson, db),
                nameof(TodoItemUncompletedIntegrationEvent) => await HandleTodoItemUncompletedAsync(eventJson, db),
                nameof(TodoItemDeletedIntegrationEvent) => await HandleTodoItemDeletedAsync(eventJson, db),
                _ => HandleUnknownEvent(baseEvent.EventType)
            };

            if (!processed)
                return false;

            // Mark event as processed
            db.ProcessedEvents.Add(new ProcessedEvent
            {
                EventId = baseEvent.EventId,
                EventType = baseEvent.EventType,
                ProcessedAt = DateTime.UtcNow
            });

            await db.SaveChangesAsync();
            _logger.LogInformation("Processed event {EventType} with ID {EventId}", baseEvent.EventType, baseEvent.EventId);
            return true;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing event: {EventJson}", eventJson);
            return false;
        }
    }

    private async Task<bool> HandleTodoListCreatedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoListCreatedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var existing = await db.TodoLists.FindAsync(evt.TodoListId);
        if (existing != null)
        {
            _logger.LogDebug("TodoList {Id} already exists, skipping creation", evt.TodoListId);
            return true;
        }

        var todoList = new TodoList
        {
            Id = evt.TodoListId,
            TenantId = evt.TenantId,
            UserId = evt.UserId,
            Title = evt.Title,
            Description = evt.Description,
            CreatedAt = evt.CreatedAt,
            IsDeleted = false
        };

        db.TodoLists.Add(todoList);
        _logger.LogDebug("Created TodoList {Id}: {Title}", todoList.Id, todoList.Title);
        return true;
    }

    private async Task<bool> HandleTodoListUpdatedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoListUpdatedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var todoList = await db.TodoLists.FindAsync(evt.TodoListId);
        if (todoList == null)
        {
            _logger.LogWarning("TodoList {Id} not found for update", evt.TodoListId);
            return true; // Still mark as processed
        }

        todoList.Title = evt.Title;
        todoList.Description = evt.Description;
        todoList.UpdatedAt = evt.UpdatedAt;

        _logger.LogDebug("Updated TodoList {Id}: {Title}", todoList.Id, todoList.Title);
        return true;
    }

    private async Task<bool> HandleTodoListDeletedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoListDeletedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var todoList = await db.TodoLists.FindAsync(evt.TodoListId);
        if (todoList == null)
        {
            _logger.LogWarning("TodoList {Id} not found for deletion", evt.TodoListId);
            return true; // Still mark as processed
        }

        todoList.IsDeleted = true;
        todoList.DeletedAt = evt.DeletedAt;

        _logger.LogDebug("Soft-deleted TodoList {Id}", todoList.Id);
        return true;
    }

    private async Task<bool> HandleTodoItemCreatedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoItemCreatedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var existing = await db.TodoItems.FindAsync(evt.TodoItemId);
        if (existing != null)
        {
            _logger.LogDebug("TodoItem {Id} already exists, skipping creation", evt.TodoItemId);
            return true;
        }

        var todoItem = new TodoItem
        {
            Id = evt.TodoItemId,
            TodoListId = evt.TodoListId,
            TenantId = evt.TenantId,
            Title = evt.Title,
            Description = evt.Description,
            DueDate = evt.DueDate,
            Priority = evt.Priority,
            CreatedAt = evt.CreatedAt,
            IsCompleted = false,
            IsDeleted = false
        };

        db.TodoItems.Add(todoItem);
        _logger.LogDebug("Created TodoItem {Id}: {Title}", todoItem.Id, todoItem.Title);
        return true;
    }

    private async Task<bool> HandleTodoItemUpdatedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoItemUpdatedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var todoItem = await db.TodoItems.FindAsync(evt.TodoItemId);
        if (todoItem == null)
        {
            _logger.LogWarning("TodoItem {Id} not found for update", evt.TodoItemId);
            return true; // Still mark as processed
        }

        todoItem.Title = evt.Title;
        todoItem.Description = evt.Description;
        todoItem.DueDate = evt.DueDate;
        todoItem.Priority = evt.Priority;
        todoItem.UpdatedAt = evt.UpdatedAt;

        _logger.LogDebug("Updated TodoItem {Id}: {Title}", todoItem.Id, todoItem.Title);
        return true;
    }

    private async Task<bool> HandleTodoItemCompletedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoItemCompletedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var todoItem = await db.TodoItems.FindAsync(evt.TodoItemId);
        if (todoItem == null)
        {
            _logger.LogWarning("TodoItem {Id} not found for completion", evt.TodoItemId);
            return true; // Still mark as processed
        }

        todoItem.IsCompleted = true;
        todoItem.CompletedAt = evt.CompletedAt;

        _logger.LogDebug("Completed TodoItem {Id}: {Title}", todoItem.Id, todoItem.Title);
        return true;
    }

    private async Task<bool> HandleTodoItemUncompletedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoItemUncompletedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var todoItem = await db.TodoItems.FindAsync(evt.TodoItemId);
        if (todoItem == null)
        {
            _logger.LogWarning("TodoItem {Id} not found for uncomplete", evt.TodoItemId);
            return true; // Still mark as processed
        }

        todoItem.IsCompleted = false;
        todoItem.CompletedAt = null;

        _logger.LogDebug("Uncompleted TodoItem {Id}: {Title}", todoItem.Id, todoItem.Title);
        return true;
    }

    private async Task<bool> HandleTodoItemDeletedAsync(string eventJson, AppDbContext db)
    {
        var evt = JsonSerializer.Deserialize<TodoItemDeletedIntegrationEvent>(eventJson, JsonOptions);
        if (evt == null) return false;

        var todoItem = await db.TodoItems.FindAsync(evt.TodoItemId);
        if (todoItem == null)
        {
            _logger.LogWarning("TodoItem {Id} not found for deletion", evt.TodoItemId);
            return true; // Still mark as processed
        }

        todoItem.IsDeleted = true;
        todoItem.DeletedAt = evt.DeletedAt;

        _logger.LogDebug("Soft-deleted TodoItem {Id}", todoItem.Id);
        return true;
    }

    private bool HandleUnknownEvent(string eventType)
    {
        _logger.LogWarning("Unknown event type: {EventType}", eventType);
        return false;
    }
}
