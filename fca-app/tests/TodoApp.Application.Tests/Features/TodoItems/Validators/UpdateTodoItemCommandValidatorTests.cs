using FluentAssertions;
using TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;
using TodoApp.Domain.Enums;

namespace TodoApp.Application.Tests.Features.TodoItems.Validators;

public class UpdateTodoItemCommandValidatorTests
{
    private readonly UpdateTodoItemCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldNotHaveErrors()
    {
        // Arrange
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            "Updated Task",
            "Updated description",
            DateTime.UtcNow.AddDays(7),
            TodoPriority.High);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_WithValidCommandWithoutOptionalFields_ShouldNotHaveErrors()
    {
        // Arrange
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            "Updated Task",
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_WithEmptyId_ShouldHaveError()
    {
        // Arrange
        var command = new UpdateTodoItemCommand(
            Guid.Empty,
            "Valid Title",
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Id" && e.ErrorMessage == "Id é obrigatório");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyTitle_ShouldHaveError(string? title)
    {
        // Arrange
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            title!,
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Title" && e.ErrorMessage == "Título é obrigatório");
    }

    [Fact]
    public void Validate_WithTitleTooLong_ShouldHaveError()
    {
        // Arrange
        var title = new string('A', 201);
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            title,
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Title" && e.ErrorMessage == "Título deve ter no máximo 200 caracteres");
    }

    [Fact]
    public void Validate_WithDescriptionTooLong_ShouldHaveError()
    {
        // Arrange
        var description = new string('A', 1001);
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            "Valid Title",
            description,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description" && e.ErrorMessage == "Descrição deve ter no máximo 1000 caracteres");
    }

    [Fact]
    public void Validate_WithMaxLengthTitle_ShouldNotHaveError()
    {
        // Arrange
        var title = new string('A', 200);
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            title,
            null,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Validate_WithMaxLengthDescription_ShouldNotHaveError()
    {
        // Arrange
        var description = new string('A', 1000);
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            "Valid Title",
            description,
            null,
            TodoPriority.Low);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData(TodoPriority.Low)]
    [InlineData(TodoPriority.Medium)]
    [InlineData(TodoPriority.High)]
    [InlineData(TodoPriority.Critical)]
    public void Validate_WithAllPriorities_ShouldNotHaveError(TodoPriority priority)
    {
        // Arrange
        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(),
            "Valid Title",
            null,
            null,
            priority);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
