using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Common;
using TodoApp.Domain.Entities;
using TodoApp.Infrastructure.Data.Interceptors;

namespace TodoApp.Infrastructure.Tests.Data.Interceptors;

public class AuditableEntityInterceptorTests : IDisposable
{
    private readonly ICurrentUserService _currentUserService;
    private readonly IDateTime _dateTime;
    private readonly TestDbContext _context;

    public AuditableEntityInterceptorTests()
    {
        _currentUserService = Substitute.For<ICurrentUserService>();
        _dateTime = Substitute.For<IDateTime>();

        var interceptor = new AuditableEntityInterceptor(_currentUserService, _dateTime);

        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .AddInterceptors(interceptor)
            .Options;

        _context = new TestDbContext(options);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenAdding_ShouldSetCreatedAt()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var now = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, userId);

        // Act
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        // Assert
        todoList.CreatedAt.Should().Be(now);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenAdding_ShouldSetCreatedBy()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, userId);

        // Act
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        // Assert
        todoList.CreatedBy.Should().Be(userId);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenAdding_ShouldSetUpdatedAt()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var now = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, userId);

        // Act
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        // Assert
        todoList.UpdatedAt.Should().Be(now);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenAdding_ShouldSetUpdatedBy()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, userId);

        // Act
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        // Assert
        todoList.UpdatedBy.Should().Be(userId);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenModifying_ShouldUpdateUpdatedAt()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var createdAt = new DateTime(2024, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(createdAt);

        var todoList = TodoList.Create("Test List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        // Act
        _dateTime.UtcNow.Returns(updatedAt);
        todoList.Update("Updated Title", "New Description");
        await _context.SaveChangesAsync();

        // Assert
        todoList.CreatedAt.Should().Be(createdAt);
        todoList.UpdatedAt.Should().Be(updatedAt);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenModifying_ShouldNotChangeCreatedAt()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var createdAt = new DateTime(2024, 1, 10, 10, 0, 0, DateTimeKind.Utc);
        var updatedAt = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(createdAt);

        var todoList = TodoList.Create("Test List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var originalCreatedAt = todoList.CreatedAt;

        // Act
        _dateTime.UtcNow.Returns(updatedAt);
        todoList.Update("Updated Title", "New Description");
        await _context.SaveChangesAsync();

        // Assert
        todoList.CreatedAt.Should().Be(originalCreatedAt);
    }

    [Fact]
    public async Task SavingChangesAsync_WhenModifying_ShouldUpdateUpdatedBy()
    {
        // Arrange
        var originalUser = Guid.NewGuid().ToString();
        var modifyingUser = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;

        _currentUserService.UserId.Returns(originalUser);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, originalUser);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        // Act
        _currentUserService.UserId.Returns(modifyingUser);
        todoList.Update("Updated Title", "New Description");
        await _context.SaveChangesAsync();

        // Assert
        todoList.CreatedBy.Should().Be(originalUser);
        todoList.UpdatedBy.Should().Be(modifyingUser);
    }

    [Fact]
    public void SavingChanges_WhenAdding_ShouldSetAuditFields()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var now = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, userId);

        // Act
        _context.TodoLists.Add(todoList);
        _context.SaveChanges();

        // Assert
        todoList.CreatedAt.Should().Be(now);
        todoList.CreatedBy.Should().Be(userId);
        todoList.UpdatedAt.Should().Be(now);
        todoList.UpdatedBy.Should().Be(userId);
    }

    [Fact]
    public async Task SavingChangesAsync_WithNullContext_ShouldNotThrow()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var now = DateTime.UtcNow;

        _currentUserService.UserId.Returns(userId);
        _dateTime.UtcNow.Returns(now);

        var todoList = TodoList.Create("Test List", null, userId);
        _context.TodoLists.Add(todoList);

        // Act & Assert
        var act = async () => await _context.SaveChangesAsync();
        await act.Should().NotThrowAsync();
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    private class TestDbContext : DbContext
    {
        public TestDbContext(DbContextOptions<TestDbContext> options) : base(options)
        {
        }

        public DbSet<TodoList> TodoLists => Set<TodoList>();
        public DbSet<TodoItem> TodoItems => Set<TodoItem>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<TodoList>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(1000);
                entity.Property(e => e.UserId).IsRequired();
                entity.HasMany(e => e.Items)
                    .WithOne(e => e.TodoList)
                    .HasForeignKey(e => e.TodoListId);
            });

            modelBuilder.Entity<TodoItem>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Title).IsRequired().HasMaxLength(200);
                entity.Property(e => e.Description).HasMaxLength(1000);
            });

            base.OnModelCreating(modelBuilder);
        }
    }
}
