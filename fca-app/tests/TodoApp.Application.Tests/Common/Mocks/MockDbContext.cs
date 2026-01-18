using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Common;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Tests.Common.Mocks;

public class MockDbContext : DbContext, IApplicationDbContext
{
    private readonly Guid? _tenantId;

    public MockDbContext(DbContextOptions<MockDbContext> options) : base(options)
    {
    }

    public MockDbContext(DbContextOptions<MockDbContext> options, Guid tenantId) : base(options)
    {
        _tenantId = tenantId;
    }

    public DbSet<Tenant> Tenants => Set<Tenant>();
    public DbSet<TodoList> TodoLists => Set<TodoList>();
    public DbSet<TodoItem> TodoItems => Set<TodoItem>();
    public DbSet<IntegrationEventOutbox> IntegrationEventOutbox => Set<IntegrationEventOutbox>();
    public DbSet<ProcessedClientEvent> ProcessedClientEvents => Set<ProcessedClientEvent>();

    public override int SaveChanges()
    {
        UpdateAuditableEntities();
        return base.SaveChanges();
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateAuditableEntities();
        return base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateAuditableEntities()
    {
        var now = DateTime.UtcNow;
        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added)
            {
                entry.Entity.CreatedAt = now;

                // Set TenantId for new entities if not already set
                if (entry.Entity.TenantId == Guid.Empty && _tenantId.HasValue)
                {
                    entry.Entity.SetTenantId(_tenantId.Value);
                }
            }

            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Entity.UpdatedAt = now;
            }
        }
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Tenant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Slug).IsRequired().HasMaxLength(100);
            entity.HasIndex(e => e.Slug).IsUnique();
        });

        modelBuilder.Entity<TodoList>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.HasMany(e => e.Items)
                .WithOne(e => e.TodoList)
                .HasForeignKey(e => e.TodoListId);
        });

        modelBuilder.Entity<TodoItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.TenantId).IsRequired();
        });

        modelBuilder.Entity<IntegrationEventOutbox>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Payload).IsRequired();
            entity.Property(e => e.CreatedAt).IsRequired();
        });

        modelBuilder.Entity<ProcessedClientEvent>(entity =>
        {
            entity.HasKey(e => e.EventId);
            entity.Property(e => e.ClientId).IsRequired();
            entity.Property(e => e.TenantId).IsRequired();
            entity.Property(e => e.EventType).IsRequired().HasMaxLength(256);
            entity.Property(e => e.ProcessedAt).IsRequired();
        });

        base.OnModelCreating(modelBuilder);
    }

    public static MockDbContext Create()
    {
        var options = new DbContextOptionsBuilder<MockDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new MockDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    public static MockDbContext Create(Guid tenantId)
    {
        var options = new DbContextOptionsBuilder<MockDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new MockDbContext(options, tenantId);
        context.Database.EnsureCreated();
        return context;
    }
}
