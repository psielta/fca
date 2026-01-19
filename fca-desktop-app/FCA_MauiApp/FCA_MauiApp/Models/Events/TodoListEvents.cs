using System.Text.Json.Serialization;

namespace FCA_MauiApp.Models.Events;

/// <summary>
/// Event raised when a todo list is created.
/// </summary>
public record TodoListCreatedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("userId")]
    public string UserId { get; init; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; init; }
}

/// <summary>
/// Event raised when a todo list is updated.
/// </summary>
public record TodoListUpdatedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("title")]
    public string Title { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("updatedAt")]
    public DateTime UpdatedAt { get; init; }
}

/// <summary>
/// Event raised when a todo list is deleted.
/// </summary>
public record TodoListDeletedIntegrationEvent : IntegrationEventBase
{
    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; init; }

    [JsonPropertyName("deletedAt")]
    public DateTime DeletedAt { get; init; }
}
