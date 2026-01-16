using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.Infrastructure.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options), IApplicationDbContext
{
    public DbSet<TodoList> TodoLists => Set<TodoList>();
    public DbSet<TodoItem> TodoItems => Set<TodoItem>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Renomear tabelas do Identity para snake_case (convenção PostgreSQL)
        builder.Entity<ApplicationUser>(e => e.ToTable("users"));
        builder.Entity<IdentityRole>(e => e.ToTable("roles"));
        builder.Entity<IdentityUserRole<string>>(e => e.ToTable("user_roles"));
        builder.Entity<IdentityUserClaim<string>>(e => e.ToTable("user_claims"));
        builder.Entity<IdentityUserLogin<string>>(e => e.ToTable("user_logins"));
        builder.Entity<IdentityRoleClaim<string>>(e => e.ToTable("role_claims"));
        builder.Entity<IdentityUserToken<string>>(e => e.ToTable("user_tokens"));
    }
}
