namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents a todo list persisted locally for offline access.
/// </summary>
public class TodoList
{
    public Guid Id { get; set; }
    public Guid TenantId { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }

    // Navigation
    public ICollection<TodoItem> Items { get; set; } = new List<TodoItem>();
}
