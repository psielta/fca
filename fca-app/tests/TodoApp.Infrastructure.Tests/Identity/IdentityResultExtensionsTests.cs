using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.Infrastructure.Tests.Identity;

public class IdentityResultExtensionsTests
{
    [Fact]
    public void ToApplicationResult_WhenSucceeded_ShouldReturnSuccessResult()
    {
        // Arrange
        var identityResult = IdentityResult.Success;

        // Act
        var result = identityResult.ToApplicationResult();

        // Assert
        result.Succeeded.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ToApplicationResult_WhenFailed_ShouldReturnFailureResult()
    {
        // Arrange
        var identityResult = IdentityResult.Failed(
            new IdentityError { Code = "Error1", Description = "First error" });

        // Act
        var result = identityResult.ToApplicationResult();

        // Assert
        result.Succeeded.Should().BeFalse();
    }

    [Fact]
    public void ToApplicationResult_WhenFailed_ShouldContainErrorDescriptions()
    {
        // Arrange
        var identityResult = IdentityResult.Failed(
            new IdentityError { Code = "Error1", Description = "First error" },
            new IdentityError { Code = "Error2", Description = "Second error" });

        // Act
        var result = identityResult.ToApplicationResult();

        // Assert
        result.Errors.Should().HaveCount(2);
        result.Errors.Should().Contain("First error");
        result.Errors.Should().Contain("Second error");
    }

    [Fact]
    public void ToApplicationResult_WhenFailedWithNoErrors_ShouldReturnEmptyErrors()
    {
        // Arrange
        var identityResult = IdentityResult.Failed();

        // Act
        var result = identityResult.ToApplicationResult();

        // Assert
        result.Succeeded.Should().BeFalse();
        result.Errors.Should().BeEmpty();
    }

    [Fact]
    public void ToApplicationResult_WhenFailedWithSingleError_ShouldContainSingleError()
    {
        // Arrange
        var identityResult = IdentityResult.Failed(
            new IdentityError { Code = "PasswordTooWeak", Description = "Password must be at least 8 characters" });

        // Act
        var result = identityResult.ToApplicationResult();

        // Assert
        result.Errors.Should().ContainSingle();
        result.Errors.Should().Contain("Password must be at least 8 characters");
    }

    [Fact]
    public void ToApplicationResult_PreservesErrorOrder()
    {
        // Arrange
        var identityResult = IdentityResult.Failed(
            new IdentityError { Code = "Error1", Description = "First" },
            new IdentityError { Code = "Error2", Description = "Second" },
            new IdentityError { Code = "Error3", Description = "Third" });

        // Act
        var result = identityResult.ToApplicationResult();

        // Assert
        result.Errors.Should().ContainInOrder("First", "Second", "Third");
    }
}
