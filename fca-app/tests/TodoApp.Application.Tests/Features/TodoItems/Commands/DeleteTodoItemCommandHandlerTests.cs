using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoItems.Commands.DeleteTodoItem;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Commands;

public class DeleteTodoItemCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly DeleteTodoItemCommandHandler _handler;

    public DeleteTodoItemCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new DeleteTodoItemCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidId_ShouldDeleteItem()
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

        var command = new DeleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var deletedItem = await _context.TodoItems.FindAsync(item.Id);
        deletedItem.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new DeleteTodoItemCommand(Guid.NewGuid());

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

        var command = new DeleteTodoItemCommand(item.Id);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_ShouldRemoveFromDatabase()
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

        var initialCount = await _context.TodoItems.CountAsync();
        var command = new DeleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var finalCount = await _context.TodoItems.CountAsync();
        finalCount.Should().Be(initialCount - 1);
    }

    [Fact]
    public async Task Handle_ShouldOnlyDeleteSpecifiedItem()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item1 = TodoItem.Create("Task 1", null, null, TodoPriority.Low, todoList.Id);
        var item2 = TodoItem.Create("Task 2", null, null, TodoPriority.Medium, todoList.Id);
        todoList.AddItem(item1);
        todoList.AddItem(item2);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        var command = new DeleteTodoItemCommand(item1.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var remainingItem = await _context.TodoItems.FindAsync(item2.Id);
        remainingItem.Should().NotBeNull();
        _context.TodoItems.Should().ContainSingle();
    }

    [Fact]
    public async Task Handle_ShouldNotDeleteParentTodoList()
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

        var command = new DeleteTodoItemCommand(item.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var parentList = await _context.TodoLists.FindAsync(todoList.Id);
        parentList.Should().NotBeNull();
    }
}
