using FluentAssertions;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;

namespace TodoApp.Application.Tests.Features.TodoLists.Validators;

public class CreateTodoListCommandValidatorTests
{
    private readonly CreateTodoListCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldNotHaveErrors()
    {
        // Arrange
        var command = new CreateTodoListCommand("My Todo List", "A description");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void Validate_WithValidCommandWithoutDescription_ShouldNotHaveErrors()
    {
        // Arrange
        var command = new CreateTodoListCommand("My Todo List", null);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyTitle_ShouldHaveError(string? title)
    {
        // Arrange
        var command = new CreateTodoListCommand(title!, "Description");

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
        var command = new CreateTodoListCommand(title, null);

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
        var command = new CreateTodoListCommand("Valid Title", description);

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
        var command = new CreateTodoListCommand(title, null);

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
        var command = new CreateTodoListCommand("Valid Title", description);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeTrue();
    }
}
