using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;
using TodoApp.Application.Tests.Common.Mocks;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Queries;

public class GetTodoItemsQueryHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly GetTodoItemsQueryHandler _handler;

    public GetTodoItemsQueryHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new GetTodoItemsQueryHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_ShouldReturnItemsForTodoList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var item1 = TodoItem.Create("Task 1", "Desc 1", null, TodoPriority.Low, todoList.Id);
        var item2 = TodoItem.Create("Task 2", "Desc 2", null, TodoPriority.High, todoList.Id);
        todoList.AddItem(item1);
        todoList.AddItem(item2);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task Handle_ShouldNotReturnItemsFromOtherLists()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList1 = TodoList.Create("List 1", null, userId);
        var todoList2 = TodoList.Create("List 2", null, userId);
        var item1 = TodoItem.Create("Task 1", null, null, TodoPriority.Low, todoList1.Id);
        var item2 = TodoItem.Create("Task 2", null, null, TodoPriority.Low, todoList2.Id);
        todoList1.AddItem(item1);
        todoList2.AddItem(item2);
        _context.TodoLists.AddRange(todoList1, todoList2);
        _context.TodoItems.AddRange(item1, item2);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList1.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().Title.Should().Be("Task 1");
    }

    [Fact]
    public async Task Handle_WithOtherUserList_ShouldReturnEmptyResult()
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

        var query = new GetTodoItemsQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task Handle_WithIsCompletedFilter_ShouldFilterCompletedItems()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var completedItem = TodoItem.Create("Completed", null, null, TodoPriority.Low, todoList.Id);
        completedItem.Complete();
        var pendingItem = TodoItem.Create("Pending", null, null, TodoPriority.Low, todoList.Id);
        todoList.AddItem(completedItem);
        todoList.AddItem(pendingItem);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(completedItem, pendingItem);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id, IsCompleted: true);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().Title.Should().Be("Completed");
    }

    [Fact]
    public async Task Handle_WithPriorityFilter_ShouldFilterByPriority()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var lowItem = TodoItem.Create("Low", null, null, TodoPriority.Low, todoList.Id);
        var highItem = TodoItem.Create("High", null, null, TodoPriority.High, todoList.Id);
        todoList.AddItem(lowItem);
        todoList.AddItem(highItem);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(lowItem, highItem);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id, Priority: TodoPriority.High);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().ContainSingle();
        result.Items.First().Title.Should().Be("High");
    }

    [Fact]
    public async Task Handle_ShouldReturnItemsOrderedByPriority()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var lowItem = TodoItem.Create("Low", null, null, TodoPriority.Low, todoList.Id);
        var criticalItem = TodoItem.Create("Critical", null, null, TodoPriority.Critical, todoList.Id);
        var highItem = TodoItem.Create("High", null, null, TodoPriority.High, todoList.Id);
        todoList.AddItem(lowItem);
        todoList.AddItem(criticalItem);
        todoList.AddItem(highItem);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.AddRange(lowItem, criticalItem, highItem);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.First().Title.Should().Be("Critical");
        result.Items.Last().Title.Should().Be("Low");
    }

    [Fact]
    public async Task Handle_WithPagination_ShouldReturnCorrectPage()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        for (int i = 1; i <= 25; i++)
        {
            var item = TodoItem.Create($"Task {i}", null, null, TodoPriority.Medium, todoList.Id);
            todoList.AddItem(item);
            _context.TodoItems.Add(item);
        }
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id, Page: 2, PageSize: 10);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().HaveCount(10);
        result.TotalCount.Should().Be(25);
        result.PageNumber.Should().Be(2);
        result.TotalPages.Should().Be(3);
    }

    [Fact]
    public async Task Handle_ShouldReturnEmptyWhenNoItems()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        _context.TodoLists.Add(todoList);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        result.Items.Should().BeEmpty();
        result.TotalCount.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ShouldReturnCorrectDtoProperties()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var todoList = TodoList.Create("My List", null, userId);
        var dueDate = DateTime.UtcNow.AddDays(7);
        var item = TodoItem.Create("Task", "Description", dueDate, TodoPriority.High, todoList.Id);
        todoList.AddItem(item);
        _context.TodoLists.Add(todoList);
        _context.TodoItems.Add(item);
        await _context.SaveChangesAsync();

        var query = new GetTodoItemsQuery(todoList.Id);

        // Act
        var result = await _handler.Handle(query, CancellationToken.None);

        // Assert
        var dto = result.Items.First();
        dto.Id.Should().Be(item.Id);
        dto.Title.Should().Be("Task");
        dto.Description.Should().Be("Description");
        dto.DueDate.Should().Be(dueDate);
        dto.Priority.Should().Be(TodoPriority.High);
        dto.IsCompleted.Should().BeFalse();
        dto.CompletedAt.Should().BeNull();
    }
}
