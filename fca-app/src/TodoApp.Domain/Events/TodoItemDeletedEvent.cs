using TodoApp.Domain.Common;

namespace TodoApp.Domain.Events;

public record TodoItemDeletedEvent(Guid TodoItemId, Guid TodoListId, Guid TenantId) : DomainEventBase;
