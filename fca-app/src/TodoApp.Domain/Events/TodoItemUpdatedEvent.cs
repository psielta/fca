using TodoApp.Domain.Common;
using TodoApp.Domain.Entities;

namespace TodoApp.Domain.Events;

public record TodoItemUpdatedEvent(TodoItem TodoItem) : DomainEventBase;
