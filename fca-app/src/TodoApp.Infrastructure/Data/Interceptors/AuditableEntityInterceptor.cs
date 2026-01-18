using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Common;

namespace TodoApp.Infrastructure.Data.Interceptors;

public class AuditableEntityInterceptor(
    ICurrentUserService currentUser,
    IDateTime dateTime)
    : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        UpdateEntities(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        foreach (var entry in context.ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedBy = currentUser.UserId;
                entry.Entity.CreatedAt = dateTime.UtcNow;

                // Set TenantId for new entities if not already set
                if (entry.Entity.TenantId == Guid.Empty && currentUser.TenantId.HasValue)
                {
                    entry.Entity.SetTenantId(currentUser.TenantId.Value);
                }
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                // Don't update audit fields when soft-deleting
                if (!entry.Entity.IsDeleted)
                {
                    entry.Entity.UpdatedBy = currentUser.UserId;
                    entry.Entity.UpdatedAt = dateTime.UtcNow;
                }
            }
        }
    }
}
