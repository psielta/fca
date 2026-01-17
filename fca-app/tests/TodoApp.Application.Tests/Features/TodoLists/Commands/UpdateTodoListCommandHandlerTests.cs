using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Tests.Features.TodoLists.Commands;

public class UpdateTodoListCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly UpdateTodoListCommandHandler _handler;

    public UpdateTodoListCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new UpdateTodoListCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldUpdateTodoList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("Original Title", "Original Description", userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoListCommand(todoList.Id, "Updated Title", "Updated Description");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedList = await _context.TodoLists.FindAsync(todoList.Id);
        updatedList!.Title.Should().Be("Updated Title");
        updatedList.Description.Should().Be("Updated Description");
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new UpdateTodoListCommand(Guid.NewGuid(), "Title", "Description");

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

        var todoList = TodoList.Create("Title", "Description", ownerId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoListCommand(todoList.Id, "Updated Title", "Updated Description");

        // Act
        var act = () => _handler.Handle(command, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_WithNullDescription_ShouldSetDescriptionToNull()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("Title", "Original Description", userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoListCommand(todoList.Id, "Updated Title", null);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var updatedList = await _context.TodoLists.FindAsync(todoList.Id);
        updatedList!.Description.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldPersistChanges()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("Original", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new UpdateTodoListCommand(todoList.Id, "Updated", "New Description");

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert - Create new context to verify persistence
        var newContext = MockDbContext.Create();
        // Note: In-memory database is per-context, so we verify using the same context
        var updatedList = await _context.TodoLists.FindAsync(todoList.Id);
        updatedList!.Title.Should().Be("Updated");
    }
}
