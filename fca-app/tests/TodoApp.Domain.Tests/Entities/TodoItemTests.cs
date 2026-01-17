using Bogus;
using FluentAssertions;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;
using TodoApp.Domain.Exceptions;

namespace TodoApp.Domain.Tests.Entities;

public class TodoItemTests
{
    private readonly Faker _faker = new();

    [Fact]
    public void Create_WithValidData_ShouldCreateTodoItem()
    {
        // Arrange
        var title = _faker.Lorem.Sentence(3);
        var description = _faker.Lorem.Paragraph();
        var dueDate = DateTime.UtcNow.AddDays(7);
        var priority = TodoPriority.High;
        var todoListId = Guid.NewGuid();

        // Act
        var item = TodoItem.Create(title, description, dueDate, priority, todoListId);

        // Assert
        item.Should().NotBeNull();
        item.Id.Should().NotBeEmpty();
        item.Title.Should().Be(title.Trim());
        item.Description.Should().Be(description.Trim());
        item.DueDate.Should().Be(dueDate);
        item.Priority.Should().Be(priority);
        item.TodoListId.Should().Be(todoListId);
        item.IsCompleted.Should().BeFalse();
        item.CompletedAt.Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_WithInvalidTitle_ShouldThrowDomainException(string? invalidTitle)
    {
        // Act
        var act = () => TodoItem.Create(invalidTitle!, null, null, TodoPriority.Low, Guid.NewGuid());

        // Assert
        act.Should().Throw<DomainException>()
            .WithMessage("*Título*obrigatório*");
    }

    [Fact]
    public void Complete_WhenNotCompleted_ShouldMarkAsCompleted()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        var beforeComplete = DateTime.UtcNow;

        // Act
        item.Complete();

        // Assert
        item.IsCompleted.Should().BeTrue();
        item.CompletedAt.Should().NotBeNull();
        item.CompletedAt.Should().BeOnOrAfter(beforeComplete);
    }

    [Fact]
    public void Complete_WhenAlreadyCompleted_ShouldNotChangeCompletedAt()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        item.Complete();
        var originalCompletedAt = item.CompletedAt;

        // Act
        item.Complete();

        // Assert
        item.CompletedAt.Should().Be(originalCompletedAt);
    }

    [Fact]
    public void Uncomplete_WhenCompleted_ShouldMarkAsNotCompleted()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        item.Complete();

        // Act
        item.Uncomplete();

        // Assert
        item.IsCompleted.Should().BeFalse();
        item.CompletedAt.Should().BeNull();
    }

    [Fact]
    public void Update_WithValidData_ShouldUpdateAllFields()
    {
        // Arrange
        var item = TodoItem.Create("Original", "Desc", null, TodoPriority.Low, Guid.NewGuid());
        var newTitle = _faker.Lorem.Sentence(3);
        var newDescription = _faker.Lorem.Paragraph();
        var newDueDate = DateTime.UtcNow.AddDays(14);
        var newPriority = TodoPriority.Critical;

        // Act
        item.Update(newTitle, newDescription, newDueDate, newPriority);

        // Assert
        item.Title.Should().Be(newTitle.Trim());
        item.Description.Should().Be(newDescription.Trim());
        item.DueDate.Should().Be(newDueDate);
        item.Priority.Should().Be(newPriority);
    }

    [Theory]
    [InlineData(TodoPriority.Low)]
    [InlineData(TodoPriority.Medium)]
    [InlineData(TodoPriority.High)]
    [InlineData(TodoPriority.Critical)]
    public void Create_WithDifferentPriorities_ShouldSetCorrectPriority(TodoPriority priority)
    {
        // Act
        var item = TodoItem.Create("Task", null, null, priority, Guid.NewGuid());

        // Assert
        item.Priority.Should().Be(priority);
    }

    [Fact]
    public void Create_ShouldTrimWhitespaceFromTitle()
    {
        // Arrange
        var titleWithWhitespace = "   My Task   ";

        // Act
        var item = TodoItem.Create(titleWithWhitespace, null, null, TodoPriority.Low, Guid.NewGuid());

        // Assert
        item.Title.Should().Be("My Task");
    }

    [Fact]
    public void Create_ShouldTrimWhitespaceFromDescription()
    {
        // Arrange
        var descriptionWithWhitespace = "   My Description   ";

        // Act
        var item = TodoItem.Create("Task", descriptionWithWhitespace, null, TodoPriority.Low, Guid.NewGuid());

        // Assert
        item.Description.Should().Be("My Description");
    }

    [Fact]
    public void Update_ShouldPreserveIsCompletedStatus()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        item.Complete();
        var isCompletedBefore = item.IsCompleted;

        // Act
        item.Update("Updated Task", "New Description", DateTime.UtcNow.AddDays(7), TodoPriority.High);

        // Assert
        item.IsCompleted.Should().Be(isCompletedBefore);
        item.IsCompleted.Should().BeTrue();
    }

    [Fact]
    public void Update_ShouldPreserveCompletedAt()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());
        item.Complete();
        var completedAtBefore = item.CompletedAt;

        // Act
        item.Update("Updated Task", "New Description", DateTime.UtcNow.AddDays(7), TodoPriority.High);

        // Assert
        item.CompletedAt.Should().Be(completedAtBefore);
        item.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public void Update_CanSetDescriptionToNull()
    {
        // Arrange
        var item = TodoItem.Create("Task", "Original Description", null, TodoPriority.Low, Guid.NewGuid());

        // Act
        item.Update("Task", null, null, TodoPriority.Low);

        // Assert
        item.Description.Should().BeNull();
    }

    [Fact]
    public void Uncomplete_WhenNotCompleted_ShouldRemainNotCompleted()
    {
        // Arrange
        var item = TodoItem.Create("Task", null, null, TodoPriority.Low, Guid.NewGuid());

        // Act
        item.Uncomplete();

        // Assert
        item.IsCompleted.Should().BeFalse();
        item.CompletedAt.Should().BeNull();
    }
}
