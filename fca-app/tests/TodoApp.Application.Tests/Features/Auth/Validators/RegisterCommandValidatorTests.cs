using FluentAssertions;
using TodoApp.Application.Features.Auth.Commands.Register;

namespace TodoApp.Application.Tests.Features.Auth.Validators;

public class RegisterCommandValidatorTests
{
    private readonly RegisterCommandValidator _validator = new();

    [Fact]
    public void Validate_WithValidCommand_ShouldNotHaveErrors()
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", "Password123", "John Doe");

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
    public void Validate_WithEmptyEmail_ShouldHaveError(string? email)
    {
        // Arrange
        var command = new RegisterCommand(email!, "Password123", "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email" && e.ErrorMessage == "Email é obrigatório");
    }

    [Theory]
    [InlineData("invalid")]
    [InlineData("invalid@")]
    [InlineData("@invalid.com")]
    [InlineData("invalid.com")]
    public void Validate_WithInvalidEmail_ShouldHaveError(string email)
    {
        // Arrange
        var command = new RegisterCommand(email, "Password123", "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Email" && e.ErrorMessage == "Email inválido");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyPassword_ShouldHaveError(string? password)
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", password!, "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage == "Senha é obrigatória");
    }

    [Fact]
    public void Validate_WithShortPassword_ShouldHaveError()
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", "Pass1", "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage == "Senha deve ter no mínimo 8 caracteres");
    }

    [Fact]
    public void Validate_WithPasswordWithoutUppercase_ShouldHaveError()
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", "password123", "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage == "Senha deve conter pelo menos uma letra maiúscula");
    }

    [Fact]
    public void Validate_WithPasswordWithoutLowercase_ShouldHaveError()
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", "PASSWORD123", "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage == "Senha deve conter pelo menos uma letra minúscula");
    }

    [Fact]
    public void Validate_WithPasswordWithoutNumber_ShouldHaveError()
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", "Passworddd", "John Doe");

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Password" && e.ErrorMessage == "Senha deve conter pelo menos um número");
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_WithEmptyFullName_ShouldHaveError(string? fullName)
    {
        // Arrange
        var command = new RegisterCommand("test@example.com", "Password123", fullName!);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "FullName" && e.ErrorMessage == "Nome completo é obrigatório");
    }

    [Fact]
    public void Validate_WithFullNameTooLong_ShouldHaveError()
    {
        // Arrange
        var fullName = new string('A', 201);
        var command = new RegisterCommand("test@example.com", "Password123", fullName);

        // Act
        var result = _validator.Validate(command);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "FullName" && e.ErrorMessage == "Nome deve ter no máximo 200 caracteres");
    }
}
