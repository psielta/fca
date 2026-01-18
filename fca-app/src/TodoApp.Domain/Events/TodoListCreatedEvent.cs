using TodoApp.Domain.Common;
using TodoApp.Domain.Entities;

namespace TodoApp.Domain.Events;

public record TodoListCreatedEvent(TodoList TodoList) : DomainEventBase;
