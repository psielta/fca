using Microsoft.EntityFrameworkCore;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Common.Interfaces;

public interface IApplicationDbContext
{
    DbSet<Tenant> Tenants { get; }
    DbSet<TodoList> TodoLists { get; }
    DbSet<TodoItem> TodoItems { get; }
    DbSet<IntegrationEventOutbox> IntegrationEventOutbox { get; }
    DbSet<ProcessedClientEvent> ProcessedClientEvents { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
