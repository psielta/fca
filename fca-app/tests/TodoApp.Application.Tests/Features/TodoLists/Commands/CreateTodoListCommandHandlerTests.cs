using FluentAssertions;
using NSubstitute;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.Application.Tests.Common.Mocks;

namespace TodoApp.Application.Tests.Features.TodoLists.Commands;

public class CreateTodoListCommandHandlerTests
{
    private readonly MockDbContext _context;
    private readonly ICurrentUserService _currentUserService;
    private readonly CreateTodoListCommandHandler _handler;

    public CreateTodoListCommandHandlerTests()
    {
        _context = MockDbContext.Create();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _handler = new CreateTodoListCommandHandler(_context, _currentUserService);
    }

    [Fact]
    public async Task Handle_WithValidCommand_ShouldCreateTodoList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new CreateTodoListCommand("My Todo List", "A description");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Id.Should().NotBeEmpty();
        result.Title.Should().Be("My Todo List");
        result.Description.Should().Be("A description");

        var todoList = await _context.TodoLists.FindAsync(result.Id);
        todoList.Should().NotBeNull();
        todoList!.Title.Should().Be("My Todo List");
        todoList.Description.Should().Be("A description");
        todoList.UserId.Should().Be(userId);
    }

    [Fact]
    public async Task Handle_WithNullDescription_ShouldCreateTodoListWithNullDescription()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new CreateTodoListCommand("My Todo List", null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Description.Should().BeNull();

        var todoList = await _context.TodoLists.FindAsync(result.Id);
        todoList.Should().NotBeNull();
        todoList!.Description.Should().BeNull();
    }

    [Fact]
    public async Task Handle_ShouldPersistTodoList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new CreateTodoListCommand("My Todo List", "Description");

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        _context.TodoLists.Should().ContainSingle(x => x.Id == result.Id);
    }

    [Fact]
    public async Task Handle_ShouldReturnResponseWithValidId()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command = new CreateTodoListCommand("My Todo List", null);

        // Act
        var result = await _handler.Handle(command, CancellationToken.None);

        // Assert
        result.Id.Should().NotBe(Guid.Empty);
    }

    [Fact]
    public async Task Handle_MultipleCalls_ShouldCreateDifferentIds()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        _currentUserService.UserId.Returns(userId);

        var command1 = new CreateTodoListCommand("List 1", null);
        var command2 = new CreateTodoListCommand("List 2", null);

        // Act
        var result1 = await _handler.Handle(command1, CancellationToken.None);
        var result2 = await _handler.Handle(command2, CancellationToken.None);

        // Assert
        result1.Id.Should().NotBe(result2.Id);
        _context.TodoLists.Should().HaveCount(2);
    }
}
