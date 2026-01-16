using TodoApp.Domain.Common;
using TodoApp.Domain.Enums;
using TodoApp.Domain.Exceptions;

namespace TodoApp.Domain.Entities;

public class TodoItem : BaseEntity
{
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public bool IsCompleted { get; private set; }
    public DateTime? DueDate { get; private set; }
    public TodoPriority Priority { get; private set; }
    public DateTime? CompletedAt { get; private set; }

    public Guid TodoListId { get; private set; }
    public TodoList TodoList { get; private set; } = null!;

    private TodoItem() { }

    public static TodoItem Create(
        string title,
        string? description,
        DateTime? dueDate,
        TodoPriority priority,
        Guid todoListId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        return new TodoItem
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            DueDate = dueDate,
            Priority = priority,
            TodoListId = todoListId,
            IsCompleted = false
        };
    }

    public void Update(string title, string? description, DateTime? dueDate, TodoPriority priority)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        Title = title.Trim();
        Description = description?.Trim();
        DueDate = dueDate;
        Priority = priority;
    }

    public void Complete()
    {
        if (IsCompleted) return;

        IsCompleted = true;
        CompletedAt = DateTime.UtcNow;
    }

    public void Uncomplete()
    {
        IsCompleted = false;
        CompletedAt = null;
    }
}
