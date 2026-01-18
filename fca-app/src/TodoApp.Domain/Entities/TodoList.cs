using TodoApp.Domain.Common;
using TodoApp.Domain.Exceptions;

namespace TodoApp.Domain.Entities;

public class TodoList : AggregateRoot
{
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public string UserId { get; private set; } = string.Empty;

    private readonly List<TodoItem> _items = [];
    public IReadOnlyCollection<TodoItem> Items => _items.AsReadOnly();

    private TodoList() { }

    public static TodoList Create(string title, string? description, string userId)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        return new TodoList
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            UserId = userId
        };
    }

    public void Update(string title, string? description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        Title = title.Trim();
        Description = description?.Trim();
    }

    public void AddItem(TodoItem item)
    {
        _items.Add(item);
    }
}
