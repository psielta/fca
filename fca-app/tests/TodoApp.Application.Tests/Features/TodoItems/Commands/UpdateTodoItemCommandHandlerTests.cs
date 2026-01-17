using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Commands;

public class UpdateTodoItemCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly UpdateTodoItemCommandHandler _handler;

    public UpdateTodoItemCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new UpdateTodoItemCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldUpdateTodoItem()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Original Task", "Original Desc", null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var newDueDate = DateTime.UtcNow.AddDays(14);
        var command = new UpdateTodoItemCommand(
            item.Id,
            "Updated Task",
            "Updated Description",
            newDueDate,
            TodoPriority.Critical);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedItem = await _context.TodoItems.FindAsync(item.Id);
        updatedItem!.Title.Should().Be("Updated Task");
        updatedItem.Description.Should().Be("Updated Description");
        updatedItem.DueDate.Should().Be(newDueDate);
        updatedItem.Priority.Should().Be(TodoPriority.Critical);
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            "Title",
            null,
            null,
            TodoPriority.Low);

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

        var command = new UpdateTodoItemCommand(
            item.Id,
            "Updated",
            null,
            null,
            TodoPriority.High);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_ShouldNotAffectCompletionStatus()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, todoList.Id);
        item.Complete();
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoItemCommand(
            item.Id,
            "Updated Task",
            "New Description",
            null,
            TodoPriority.High);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedItem = await _context.TodoItems.FindAsync(item.Id);
        updatedItem!.IsCompleted.Should().BeTrue();
        updatedItem.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithNullDescription_ShouldSetDescriptionToNull()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", "Original Desc", null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoItemCommand(
            item.Id,
            "Updated Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedItem = await _context.TodoItems.FindAsync(item.Id);
        updatedItem!.Description.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldPersistChanges()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Original", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoItemCommand(
            item.Id,
            "Updated",
            "Description",
            null,
            TodoPriority.High);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var persistedItem = await _context.TodoItems.FindAsync(item.Id);
        persistedItem!.Title.Should().Be("Updated");
    }
}
