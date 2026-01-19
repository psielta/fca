using FCA_MauiApp.Models.Enums;

namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents a todo item persisted locally for offline access.
/// </summary>
public class TodoItem
{
    public Guid Id { get; set; }
    public Guid TodoListId { get; set; }
    public Guid TenantId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsCompleted { get; set; }
    public DateTime? DueDate { get; set; }
    public TodoPriority Priority { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public TodoList TodoList { get; set; } = null!;
}
