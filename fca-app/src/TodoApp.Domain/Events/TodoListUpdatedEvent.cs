using TodoApp.Domain.Common;
using TodoApp.Domain.Entities;

namespace TodoApp.Domain.Events;

public record TodoListUpdatedEvent(TodoList TodoList) : DomainEventBase;
