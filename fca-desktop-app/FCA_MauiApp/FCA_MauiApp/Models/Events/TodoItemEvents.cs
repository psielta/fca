using System.Text.Json.Serialization;
using FCA_MauiApp.Models.Enums;

namespace FCA_MauiApp.Models.Events;

/// <summary>
/// Event raised when a todo item is created.
/// </summary>
public record TodoItemCreatedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoItemId")]
    public Guid TodoItemId { get; init; }

    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("dueDate")]
    public DateTime? DueDate { get; init; }

    [JsonPropertyName("priority")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TodoPriority Priority { get; init; }

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Event raised when a todo item is updated.
/// </summary>
public record TodoItemUpdatedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoItemId")]
    public Guid TodoItemId { get; init; }

    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("dueDate")]
    public DateTime? DueDate { get; init; }

    [JsonPropertyName("priority")]
    [JsonConverter(typeof(JsonStringEnumConverter))]
    public TodoPriority Priority { get; init; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; init; }
}

/// <summary>
/// Event raised when a todo item is completed.
/// </summary>
public record TodoItemCompletedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoItemId")]
    public Guid TodoItemId { get; init; }

    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("completedAt")]
    public DateTime CompletedAt { get; init; }
}

/// <summary>
/// Event raised when a todo item is deleted.
/// </summary>
public record TodoItemDeletedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoItemId")]
    public Guid TodoItemId { get; init; }

    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("deletedAt")]
    public DateTime DeletedAt { get; init; }
}

/// <summary>
/// Event raised when a todo item is marked as incomplete (uncompleted).
/// </summary>
public record TodoItemUncompletedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoItemId")]
    public Guid TodoItemId { get; init; }

    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("uncompletedAt")]
    public DateTime UncompletedAt { get; init; }
}
