using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Commands;

public class CreateTodoItemCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly CreateTodoItemCommandHandler _handler;

    public CreateTodoItemCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new CreateTodoItemCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldCreateTodoItem()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var dueDate = DateTime.UtcNow.AddDays(7);
        var command = new CreateTodoItemCommand(
            todoList.Id,
            "My Task",
            "A description",
            dueDate,
            TodoPriority.High);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Id.Should().NotBeEmpty();
        result.Title.Should().Be("My Task");
        result.Description.Should().Be("A description");
        result.DueDate.Should().Be(dueDate);
        result.Priority.Should().Be(TodoPriority.High);
        result.IsCompleted.Should().BeFalse();

        var item = await _context.TodoItems.FindAsync(result.Id);
        item.Should().NotBeNull();
        item!.Title.Should().Be("My Task");
        item.Description.Should().Be("A description");
        item.DueDate.Should().Be(dueDate);
        item.Priority.Should().Be(TodoPriority.High);
        item.TodoListId.Should().Be(todoList.Id);
    }

    [Fact]
    public async Task Handle_WithNonExistentTodoList_ShouldThrowInvalidReferenceException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new CreateTodoItemCommand(
            Guid.NewGuid(),
            "My Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidReferenceException>();
    }

    [Fact]
    public async Task Handle_WithDifferentUserId_ShouldThrowInvalidReferenceException()
    {
        // Arrange
        var ownerId = Guid.NewGuid().ToString();
        var differentUserId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(differentUserId);

        var todoList = TodoList.Create("My List", null, ownerId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new CreateTodoItemCommand(
            todoList.Id,
            "My Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidReferenceException>();
    }

    [Fact]
    public async Task Handle_WithNullOptionalFields_ShouldCreateItemWithNulls()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new CreateTodoItemCommand(
            todoList.Id,
            "My Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Description.Should().BeNull();
        result.DueDate.Should().BeNull();

        var item = await _context.TodoItems.FindAsync(result.Id);
        item!.Description.Should().BeNull();
        item.DueDate.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldCreateItemAsNotCompleted()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new CreateTodoItemCommand(
            todoList.Id,
            "My Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.IsCompleted.Should().BeFalse();

        var item = await _context.TodoItems.FindAsync(result.Id);
        item!.IsCompleted.Should().BeFalse();
        item.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldPersistItem()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new CreateTodoItemCommand(
            todoList.Id,
            "My Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        _context.TodoItems.Should().ContainSingle(x => x.Id == result.Id);
    }

    [Theory]
    [InlineData(TodoPriority.Low)]
    [InlineData(TodoPriority.Medium)]
    [InlineData(TodoPriority.High)]
    [InlineData(TodoPriority.Critical)]
    public async Task Handle_WithDifferentPriorities_ShouldSetCorrectPriority(TodoPriority priority)
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new CreateTodoItemCommand(
            todoList.Id,
            "My Task",
            null,
            null,
            priority);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Priority.Should().Be(priority);

        var item = await _context.TodoItems.FindAsync(result.Id);
        item!.Priority.Should().Be(priority);
    }
}
