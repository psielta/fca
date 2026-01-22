using FCA_MauiApp.Models.Entities;
using FCA_MauiApp.Models.Enums;

namespace FCA_MauiApp.Services.Todo;

/// <summary>
/// Service for managing todo lists and items with outbox pattern support.
/// All operations are atomic - entity changes and outbox events are committed together.
/// </summary>
public interface ITodoService
{
    // TodoList operations

    /// <summary>
    /// Creates a new todo list.
    /// </summary>
    Task<TodoList> CreateTodoListAsync(string title, string? description = null);

    /// <summary>
    /// Updates an existing todo list.
    /// </summary>
    Task<TodoList> UpdateTodoListAsync(Guid id, string title, string? description = null);

    /// <summary>
    /// Soft-deletes a todo list and all its items.
    /// </summary>
    Task DeleteTodoListAsync(Guid id);

    /// <summary>
    /// Gets a todo list by ID.
    /// </summary>
    Task<TodoList?> GetTodoListAsync(Guid id);

    /// <summary>
    /// Gets all todo lists for the current user/tenant.
    /// </summary>
    Task<List<TodoList>> GetTodoListsAsync();

    // TodoItem operations

    /// <summary>
    /// Creates a new todo item in a list.
    /// </summary>
    Task<TodoItem> CreateTodoItemAsync(
        Guid todoListId,
        string title,
        string? description = null,
        DateTime? dueDate = null,
        TodoPriority priority = TodoPriority.None);

    /// <summary>
    /// Updates an existing todo item.
    /// </summary>
    Task<TodoItem> UpdateTodoItemAsync(
        Guid id,
        string title,
        string? description = null,
        DateTime? dueDate = null,
        TodoPriority priority = TodoPriority.None);

    /// <summary>
    /// Marks a todo item as completed.
    /// </summary>
    Task<TodoItem> CompleteTodoItemAsync(Guid id);

    /// <summary>
    /// Marks a todo item as not completed.
    /// </summary>
    Task<TodoItem> UncompleteTodoItemAsync(Guid id);

    /// <summary>
    /// Soft-deletes a todo item.
    /// </summary>
    Task DeleteTodoItemAsync(Guid id);

    /// <summary>
    /// Gets a todo item by ID.
    /// </summary>
    Task<TodoItem?> GetTodoItemAsync(Guid id);

    /// <summary>
    /// Gets all items in a todo list.
    /// </summary>
    Task<List<TodoItem>> GetTodoItemsAsync(Guid todoListId);
}
