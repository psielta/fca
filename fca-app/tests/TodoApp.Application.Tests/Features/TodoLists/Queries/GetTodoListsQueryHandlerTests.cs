using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoLists.Queries;

public class GetTodoListsQueryHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly GetTodoListsQueryHandler _handler;

    public GetTodoListsQueryHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new GetTodoListsQueryHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_ShouldReturnUserTodoLists()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", "Description", userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoListsQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().Title.Should().Be("My List");
        result.Items.First().Description.Should().Be("Description");
    }

    [Fact]
    public async Task Handle_ShouldNotReturnOtherUserLists()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var otherUserId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var myList = TodoList.Create("My List", null, userId);
        var otherList = TodoList.Create("Other List", null, otherUserId);
        _context.TodoLists.AddRange(myList, otherList);
        await _context.SaveChangesAsync();

        var query = new GetTodoListsQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().Title.Should().Be("My List");
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyWhenNoLists()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var query = new GetTodoListsQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldReturnCorrectItemCount()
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

        var query = new GetTodoListsQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.First().ItemCount.Should().Be(2);
    }

    [Fact]
    public async Task Handle_ShouldReturnCorrectCompletedItemCount()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item1 = TodoItem.Create("Task 1", null, null, TodoPriority.Low, todoList.Id);
        var item2 = TodoItem.Create("Task 2", null, null, TodoPriority.Medium, todoList.Id);
        item1.Complete();
        todoList.AddItem(item1);
        todoList.AddItem(item2);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        var query = new GetTodoListsQuery();

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.First().CompletedItemCount.Should().Be(1);
    }

    [Fact]
    public async Task Handle_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        for (int i = 1; i <= 25; i++)
        {
            var todoList = TodoList.Create($"List {i}", null, userId);
            _context.TodoLists.Add(todoList);
        }
        await _context.SaveChangesAsync();

        var query = new GetTodoListsQuery(Page: 2, PageSize: 10);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(10);
        result.TotalCount.Should().Be(25);
        result.PageNumber.Should().Be(2);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task Handle_ShouldReturnPaginatedResult()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        for (int i = 1; i <= 5; i++)
        {
            var todoList = TodoList.Create($"List {i}", null, userId);
            _context.TodoLists.Add(todoList);
        }
        await _context.SaveChangesAsync();

        var query = new GetTodoListsQuery(Page: 1, PageSize: 3);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(3);
        result.TotalCount.Should().Be(5);
        result.HasNextPage.Should().BeTrue();
        result.HasPreviousPage.Should().BeFalse();
    }
}
