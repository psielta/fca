using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TodoApp.Application.Common.Events;
using TodoApp.Domain.Common;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Events;
using TodoApp.Infrastructure.Messaging;

namespace TodoApp.Infrastructure.Data.Interceptors;

public class IntegrationEventOutboxInterceptor(IMediator mediator) : SaveChangesInterceptor
{
    private readonly List<IDomainEvent> _capturedEvents = [];

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        if (eventData.Context is null)
            return await base.SavingChangesAsync(eventData, result, cancellationToken);

        // 1. Captura domain events das entidades
        var entitiesWithEvents = eventData.Context.ChangeTracker
            .Entries<IHasDomainEvents>()
            .Where(e => e.Entity.DomainEvents.Count > 0)
            .Select(e => e.Entity)
            .ToList();

        _capturedEvents.Clear();
        foreach (var entity in entitiesWithEvents)
        {
            _capturedEvents.AddRange(entity.DomainEvents);
            entity.ClearDomainEvents();
        }

        // 2. Converte para integration events e insere no outbox (ANTES do commit)
        foreach (var domainEvent in _capturedEvents)
        {
            var integrationEvent = ConvertToIntegrationEvent(domainEvent);
            if (integrationEvent != null)
            {
                var outboxEntry = new IntegrationEventOutbox
                {
                    Id = integrationEvent.EventId,
                    TenantId = integrationEvent.TenantId,
                    EventType = integrationEvent.EventType,
                    Payload = JsonSerializer.Serialize(integrationEvent, integrationEvent.GetType(),
                        new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }),
                    CreatedAt = DateTime.UtcNow
                };
                eventData.Context.Set<IntegrationEventOutbox>().Add(outboxEntry);
            }
        }

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        // Após commit bem-sucedido, publica domain events via MediatR
        // (para handlers que NÃO são de integração, ex: notificações internas)
        foreach (var domainEvent in _capturedEvents)
        {
            await mediator.Publish(domainEvent, cancellationToken);
        }
        _capturedEvents.Clear();

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    private static IIntegrationEvent? ConvertToIntegrationEvent(IDomainEvent domainEvent)
    {
        // Get origin from ClientEventContext (if processing a client event)
        var origin = ClientEventContext.Current;

        return domainEvent switch
        {
            TodoListCreatedEvent e => new TodoListCreatedIntegrationEvent
            {
                TenantId = e.TodoList.TenantId,
                TodoListId = e.TodoList.Id,
                Title = e.TodoList.Title,
                Description = e.TodoList.Description,
                UserId = e.TodoList.UserId,
                CreatedAt = e.TodoList.CreatedAt,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoListUpdatedEvent e => new TodoListUpdatedIntegrationEvent
            {
                TenantId = e.TodoList.TenantId,
                TodoListId = e.TodoList.Id,
                Title = e.TodoList.Title,
                Description = e.TodoList.Description,
                UpdatedAt = e.TodoList.UpdatedAt ?? DateTime.UtcNow,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoListDeletedEvent e => new TodoListDeletedIntegrationEvent
            {
                TenantId = e.TenantId,
                TodoListId = e.TodoListId,
                DeletedAt = e.OccurredOn,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoItemCreatedEvent e => new TodoItemCreatedIntegrationEvent
            {
                TenantId = e.TodoItem.TenantId,
                TodoItemId = e.TodoItem.Id,
                TodoListId = e.TodoItem.TodoListId,
                Title = e.TodoItem.Title,
                Description = e.TodoItem.Description,
                DueDate = e.TodoItem.DueDate,
                Priority = e.TodoItem.Priority.ToString(),
                CreatedAt = e.TodoItem.CreatedAt,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoItemUpdatedEvent e => new TodoItemUpdatedIntegrationEvent
            {
                TenantId = e.TodoItem.TenantId,
                TodoItemId = e.TodoItem.Id,
                TodoListId = e.TodoItem.TodoListId,
                Title = e.TodoItem.Title,
                Description = e.TodoItem.Description,
                DueDate = e.TodoItem.DueDate,
                Priority = e.TodoItem.Priority.ToString(),
                UpdatedAt = e.TodoItem.UpdatedAt ?? DateTime.UtcNow,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoItemCompletedEvent e => new TodoItemCompletedIntegrationEvent
            {
                TenantId = e.Item.TenantId,
                TodoItemId = e.Item.Id,
                TodoListId = e.Item.TodoListId,
                Title = e.Item.Title,
                CompletedAt = e.Item.CompletedAt ?? DateTime.UtcNow,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoItemUncompletedEvent e => new TodoItemUncompletedIntegrationEvent
            {
                TenantId = e.Item.TenantId,
                TodoItemId = e.Item.Id,
                TodoListId = e.Item.TodoListId,
                Title = e.Item.Title,
                UncompletedAt = e.OccurredOn,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            TodoItemDeletedEvent e => new TodoItemDeletedIntegrationEvent
            {
                TenantId = e.TenantId,
                TodoItemId = e.TodoItemId,
                TodoListId = e.TodoListId,
                DeletedAt = e.OccurredOn,
                OriginClientId = origin?.ClientId,
                OriginEventId = origin?.EventId
            },
            _ => null // Eventos sem integration event correspondente
        };
    }
}
