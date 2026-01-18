using TodoApp.Domain.Common;
using TodoApp.Domain.Events;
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

        var todoList = new TodoList
        {
            Id = Guid.NewGuid(),
            Title = title.Trim(),
            Description = description?.Trim(),
            UserId = userId
        };

        todoList.AddDomainEvent(new TodoListCreatedEvent(todoList));
        return todoList;
    }

    public void Update(string title, string? description)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Título é obrigatório");

        Title = title.Trim();
        Description = description?.Trim();

        AddDomainEvent(new TodoListUpdatedEvent(this));
    }

    public void AddItem(TodoItem item)
    {
        _items.Add(item);
    }

    public override void SoftDelete(string? deletedBy = null)
    {
        if (IsDeleted) return;
        base.SoftDelete(deletedBy);
        AddDomainEvent(new TodoListDeletedEvent(Id, TenantId));
    }
}
