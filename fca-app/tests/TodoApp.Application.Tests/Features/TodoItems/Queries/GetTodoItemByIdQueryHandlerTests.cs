using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Queries;

public class GetTodoItemByIdQueryHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly GetTodoItemByIdQueryHandler _handler;

    public GetTodoItemByIdQueryHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new GetTodoItemByIdQueryHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidId_ShouldReturnTodoItem()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var dueDate = DateTime.UtcNow.AddDays(7);
        var item = TodoItem.Create("My Task", "Description", dueDate, TodoPriority.High, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(item.Id);
        result.Title.Should().Be("My Task");
        result.Description.Should().Be("Description");
        result.DueDate.Should().Be(dueDate);
        result.Priority.Should().Be(TodoPriority.High);
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var query = new GetTodoItemByIdQuery(Guid.NewGuid());

        // Act
        var act = () => _handler.Handle(query, CancellationToken.None);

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

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var act = () => _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_ShouldReturnTodoListInfo()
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

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.TodoListId.Should().Be(todoList.Id);
        result.TodoListTitle.Should().Be("My List");
    }

    [Fact]
    public async Task Handle_WithCompletedItem_ShouldReturnCompletedInfo()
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

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsCompleted.Should().BeTrue();
        result.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Handle_WithPendingItem_ShouldReturnNotCompleted()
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

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.IsCompleted.Should().BeFalse();
        result.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldReturnCorrectCreatedAt()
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

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Theory]
    [InlineData(TodoPriority.Low)]
    [InlineData(TodoPriority.Medium)]
    [InlineData(TodoPriority.High)]
    [InlineData(TodoPriority.Critical)]
    public async Task Handle_ShouldReturnCorrectPriority(TodoPriority priority)
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item = TodoItem.Create("Task", null, null, priority, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemByIdQuery(item.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Priority.Should().Be(priority);
    }
}
