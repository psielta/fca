using TodoApp.Domain.Common;

namespace TodoApp.Domain.Events;

public record TodoListDeletedEvent(Guid TodoListId, Guid TenantId) : DomainEventBase;
