using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoItems.Commands.CompleteTodoItem;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Commands;

public class CompleteTodoItemCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly CompleteTodoItemCommandHandler _handler;

    public CompleteTodoItemCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new CompleteTodoItemCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidId_ShouldCompleteItem()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new CompleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var completedItem = await _context.TodoItems.FindAsync(item.Id);
        completedItem!.IsCompleted.Should().BeTrue();
        completedItem.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new CompleteTodoItemCommand(Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WithDifferentUserId_ShouldThrowNotFoundException()
    {
        // Arrange
        var ownerId = Guid.NewGuid().ToString();
        var differentUserId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(differentUserId);

        var todoList = TodoList.Create("My List", null, ownerId);
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new CompleteTodoItemCommand(item.Id);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WhenAlreadyCompleted_ShouldNotChangeCompletedAt()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, todoList.Id);
        item.Complete();
        var originalCompletedAt = item.CompletedAt;
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new CompleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var completedItem = await _context.TodoItems.FindAsync(item.Id);
        completedItem!.CompletedAt.Should().Be(originalCompletedAt);
    }

    [Fact]
    public async Task Handle_ShouldSetCompletedAtToCurrentTime()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var beforeComplete = DateTime.UtcNow;
        var command = new CompleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var completedItem = await _context.TodoItems.FindAsync(item.Id);
        completedItem!.CompletedAt.Should().BeOnOrAfter(beforeComplete);
        completedItem.CompletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task Handle_ShouldPersistChanges()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new CompleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var persistedItem = await _context.TodoItems.FindAsync(item.Id);
        persistedItem!.IsCompleted.Should().BeTrue();
    }
}
