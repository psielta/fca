using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoLists.Commands.DeleteTodoList;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;

namespace TodoApp.Application.Tests.Features.TodoLists.Commands;

public class DeleteTodoListCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly DeleteTodoListCommandHandler _handler;

    public DeleteTodoListCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new DeleteTodoListCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidId_ShouldDeleteTodoList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", "Description", userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new DeleteTodoListCommand(todoList.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var deletedList = await _context.TodoLists.FindAsync(todoList.Id);
        deletedList.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new DeleteTodoListCommand(Guid.NewGuid());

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

        var todoList = TodoList.Create("My List", "Description", ownerId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var command = new DeleteTodoListCommand(todoList.Id);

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
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var initialCount = await _context.TodoLists.CountAsync();
        var command = new DeleteTodoListCommand(todoList.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var finalCount = await _context.TodoLists.CountAsync();
        finalCount.Should().Be(initialCount - 1);
    }

    [Fact]
    public async Task Handle_ShouldOnlyDeleteSpecifiedList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList1 = TodoList.Create("List 1", null, userId);
        var todoList2 = TodoList.Create("List 2", null, userId);
        _context.TodoLists.AddRange(todoList1, todoList2);
        await _context.SaveChangesAsync();

        var command = new DeleteTodoListCommand(todoList1.Id);

        // Act
        await _handler.Handle(command, CancellationToken.None);

        // Assert
        var remainingList = await _context.TodoLists.FindAsync(todoList2.Id);
        remainingList.Should().NotBeNull();
        _context.TodoLists.Should().ContainSingle();
    }
}
