using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoLists.Queries;

public class GetTodoListByIdQueryHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly GetTodoListByIdQueryHandler _handler;

    public GetTodoListByIdQueryHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new GetTodoListByIdQueryHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidId_ShouldReturnTodoList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", "Description", userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoListByIdQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Should().NotBeNull();
        result.Id.Should().Be(todoList.Id);
        result.Title.Should().Be("My List");
        result.Description.Should().Be("Description");
    }

    [Fact]
    public async Task Handle_WithNonExistentId_ShouldThrowNotFoundException()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var query = new GetTodoListByIdQuery(Guid.NewGuid());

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

        var todoList = TodoList.Create("My List", "Description", ownerId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoListByIdQuery(todoList.Id);

        // Act
        var act = () => _handler.Handle(query, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Handle_ShouldReturnItemsInList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item1 = TodoItem.Create("Task 1", null, null, TodoPriority.High, todoList.Id);
        var item2 = TodoItem.Create("Task 2", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(item1);
        todoList.AddItem(item2);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        var query = new GetTodoListByIdQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_ShouldReturnItemsOrderedByPriority()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var lowPriorityItem = TodoItem.Create("Low", null, null, TodoPriority.Low, todoList.Id);
        var highPriorityItem = TodoItem.Create("High", null, null, TodoPriority.High, todoList.Id);
        var criticalItem = TodoItem.Create("Critical", null, null, TodoPriority.Critical, todoList.Id);
        todoList.AddItem(lowPriorityItem);
        todoList.AddItem(highPriorityItem);
        todoList.AddItem(criticalItem);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(lowPriorityItem, highPriorityItem, criticalItem);
        await _context.SaveChangesAsync();

        var query = new GetTodoListByIdQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.First().Title.Should().Be("Critical");
        result.Items.Last().Title.Should().Be("Low");
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyItemsWhenNoItems()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoListByIdQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_ShouldReturnCorrectCreatedAt()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoListByIdQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }
}
