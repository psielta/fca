using FCA_MauiApp.Models.Entities;
using FCA_MauiApp.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace FCA_MauiApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<UserSession> UserSessions { get; set; } = null!;
    public DbSet<UserRole> UserRoles { get; set; } = null!;
    public DbSet<UserPermission> UserPermissions { get; set; } = null!;
    public DbSet<TenantData> Tenants { get; set; } = null!;

    // Todo entities
    public DbSet<TodoList> TodoLists { get; set; } = null!;
    public DbSet<TodoItem> TodoItems { get; set; } = null!;
    public DbSet<ProcessedEvent> ProcessedEvents { get; set; } = null!;

    // Outbox pattern entities
    public DbSet<OutboxEvent> OutboxEvents { get; set; } = null!;
    public DbSet<ClientSettings> ClientSettings { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // UserSession configuration
        modelBuilder.Entity<UserSession>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.Email);

            entity.HasOne(e => e.Tenant)
                .WithMany()
                .HasForeignKey(e => e.TenantDataId)
                .OnDelete(DeleteBehavior.SetNull);

            entity.HasMany(e => e.Roles)
                .WithOne(r => r.UserSession)
                .HasForeignKey(r => r.UserSessionId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(e => e.Permissions)
                .WithOne(p => p.UserSession)
                .HasForeignKey(p => p.UserSessionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // UserRole configuration
        modelBuilder.Entity<UserRole>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserSessionId, e.RoleName }).IsUnique();
        });

        // UserPermission configuration
        modelBuilder.Entity<UserPermission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.UserSessionId, e.PermissionKey }).IsUnique();
        });

        // TenantData configuration
        modelBuilder.Entity<TenantData>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TenantId).IsUnique();
            entity.HasIndex(e => e.Slug).IsUnique();
        });

        // TodoList configuration
        modelBuilder.Entity<TodoList>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TenantId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.IsDeleted);

            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.UserId).HasMaxLength(100).IsRequired();

            entity.HasMany(e => e.Items)
                .WithOne(i => i.TodoList)
                .HasForeignKey(i => i.TodoListId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // TodoItem configuration
        modelBuilder.Entity<TodoItem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.TodoListId);
            entity.HasIndex(e => e.TenantId);
            entity.HasIndex(e => e.IsCompleted);
            entity.HasIndex(e => e.IsDeleted);

            entity.Property(e => e.Title).HasMaxLength(200).IsRequired();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Priority).HasConversion<int>();
        });

        // ProcessedEvent configuration
        modelBuilder.Entity<ProcessedEvent>(entity =>
        {
            entity.HasKey(e => e.EventId);
            entity.HasIndex(e => e.ProcessedAt);

            entity.Property(e => e.EventType).HasMaxLength(100).IsRequired();
        });

        // OutboxEvent configuration
        modelBuilder.Entity<OutboxEvent>(entity =>
        {
            entity.HasKey(e => e.EventId);
            entity.HasIndex(e => e.PublishedAt);
            entity.HasIndex(e => e.LocalSequence);
            entity.HasIndex(e => e.TenantId);
            entity.HasIndex(e => new { e.PublishedAt, e.LocalSequence });

            entity.Property(e => e.EventType).HasMaxLength(100).IsRequired();
            entity.Property(e => e.UserId).HasMaxLength(100).IsRequired();
            entity.Property(e => e.Payload).IsRequired();
            entity.Property(e => e.LastError).HasMaxLength(1000);
        });

        // ClientSettings configuration
        modelBuilder.Entity<ClientSettings>(entity =>
        {
            entity.HasKey(e => e.Id);
        });
    }
}
