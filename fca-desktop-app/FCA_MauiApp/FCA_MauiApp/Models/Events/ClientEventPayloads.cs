using System.Text.Json.Serialization;
using FCA_MauiApp.Models.Enums;

namespace FCA_MauiApp.Models.Events;

/// <summary>
/// Payload for TodoList events.
/// </summary>
public class TodoListPayload
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }
}

/// <summary>
/// Payload for TodoItem events.
/// </summary>
public class TodoItemPayload
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("dueDate")]
    public DateTime? DueDate { get; set; }

    [JsonPropertyName("priority")]
    public string Priority { get; set; } = TodoPriority.None.ToString();

    [JsonPropertyName("todoListId")]
    public Guid TodoListId { get; set; }

    [JsonPropertyName("isCompleted")]
    public bool IsCompleted { get; set; }
}

/// <summary>
/// Event types for client-to-backend communication.
/// </summary>
public static class ClientEventTypes
{
    public const string TodoListCreated = "TodoListCreated";
    public const string TodoListUpdated = "TodoListUpdated";
    public const string TodoListDeleted = "TodoListDeleted";
    public const string TodoItemCreated = "TodoItemCreated";
    public const string TodoItemUpdated = "TodoItemUpdated";
    public const string TodoItemCompleted = "TodoItemCompleted";
    public const string TodoItemDeleted = "TodoItemDeleted";
}
