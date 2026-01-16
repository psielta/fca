using Bogus;
using FluentAssertions;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;
using TodoApp.Domain.Exceptions;

namespace TodoApp.Domain.Tests.Entities;

public class TodoListTests
{
    private readonly Faker _faker = new();

    [Fact]
    public void Create_WithValidData_ShouldCreateTodoList()
    {
        // Arrange
        var title = _faker.Lorem.Sentence(3);
        var description = _faker.Lorem.Paragraph();
        var userId = Guid.NewGuid().ToString();

        // Act
        var todoList = TodoList.Create(title, description, userId);

        // Assert
        todoList.Should().NotBeNull();
        todoList.Id.Should().NotBeEmpty();
        todoList.Title.Should().Be(title.Trim());
        todoList.Description.Should().Be(description.Trim());
        todoList.UserId.Should().Be(userId);
        todoList.Items.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidTitle_ShouldThrowDomainException(string? invalidTitle)
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();

        // Act
        var act = () => TodoList.Create(invalidTitle!, null, userId);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Título*obrigatório*");
    }

    [Fact]
    public void Create_WithNullDescription_ShouldCreateWithNullDescription()
    {
        // Arrange
        var title = _faker.Lorem.Sentence(3);
        var userId = Guid.NewGuid().ToString();

        // Act
        var todoList = TodoList.Create(title, null, userId);

        // Assert
        todoList.Description.Should().BeNull();
    }

    [Fact]
    public void Update_WithValidData_ShouldUpdateTodoList()
    {
        // Arrange
        var todoList = TodoList.Create("Original", "Original Desc", Guid.NewGuid().ToString());
        var newTitle = _faker.Lorem.Sentence(3);
        var newDescription = _faker.Lorem.Paragraph();

        // Act
        todoList.Update(newTitle, newDescription);

        // Assert
        todoList.Title.Should().Be(newTitle.Trim());
        todoList.Description.Should().Be(newDescription.Trim());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Update_WithInvalidTitle_ShouldThrowDomainException(string? invalidTitle)
    {
        // Arrange
        var todoList = TodoList.Create("Original", null, Guid.NewGuid().ToString());

        // Act
        var act = () => todoList.Update(invalidTitle!, null);

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Título*obrigatório*");
    }

    [Fact]
    public void AddItem_ShouldAddItemToCollection()
    {
        // Arrange
        var todoList = TodoList.Create("My List", null, Guid.NewGuid().ToString());
        var item = TodoItem.Create("Task 1", null, null, TodoPriority.Medium, todoList.Id);

        // Act
        todoList.AddItem(item);

        // Assert
        todoList.Items.Should().ContainSingle();
        todoList.Items.Should().Contain(item);
    }
}
