using FluentAssertions;
using FluentValidation;
using FluentValidation.Results;
using MediatR;
using NSubstitute;
using TodoApp.Application.Common.Behaviors;
using ValidationException = TodoApp.Application.Common.Exceptions.ValidationException;

namespace TodoApp.Application.Tests.Behaviors;

public record ValidationTestRequest(string Value) : IRequest<string>;

public class ValidationBehaviorTests
{

    [Fact]
    public async Task Handle_WithNoValidators_ShouldCallNext()
    {
        // Arrange
        var validators = Enumerable.Empty<IValidator<ValidationTestRequest>>();
        var behavior = new ValidationBehavior<ValidationTestRequest, string>(validators);
        var request = new ValidationTestRequest("test");
        var expectedResponse = "response";
        var nextCalled = false;

        RequestHandlerDelegate<string> next = ct =>
        {
            nextCalled = true;
            return Task.FromResult(expectedResponse);
        };

        // Act
        var result = await behavior.Handle(request, next, CancellationToken.None);

        // Assert
        result.Should().Be(expectedResponse);
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithValidRequest_ShouldCallNext()
    {
        // Arrange
        var validator = Substitute.For<IValidator<ValidationTestRequest>>();
        validator.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult());

        var validators = new[] { validator };
        var behavior = new ValidationBehavior<ValidationTestRequest, string>(validators);
        var request = new ValidationTestRequest("test");
        var expectedResponse = "response";
        var nextCalled = false;

        RequestHandlerDelegate<string> next = ct =>
        {
            nextCalled = true;
            return Task.FromResult(expectedResponse);
        };

        // Act
        var result = await behavior.Handle(request, next, CancellationToken.None);

        // Assert
        result.Should().Be(expectedResponse);
        nextCalled.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_ShouldThrowValidationException()
    {
        // Arrange
        var validator = Substitute.For<IValidator<ValidationTestRequest>>();
        var failures = new List<ValidationFailure>
        {
            new("Value", "Value is required")
        };
        validator.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult(failures));

        var validators = new[] { validator };
        var behavior = new ValidationBehavior<ValidationTestRequest, string>(validators);
        var request = new ValidationTestRequest("");

        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        var act = () => behavior.Handle(request, next, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Handle_WithMultipleValidators_ShouldCallAllValidators()
    {
        // Arrange
        var validator1 = Substitute.For<IValidator<ValidationTestRequest>>();
        validator1.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult());

        var validator2 = Substitute.For<IValidator<ValidationTestRequest>>();
        validator2.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult());

        var validators = new[] { validator1, validator2 };
        var behavior = new ValidationBehavior<ValidationTestRequest, string>(validators);
        var request = new ValidationTestRequest("test");

        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        await behavior.Handle(request, next, CancellationToken.None);

        // Assert
        await validator1.Received(1).ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>());
        await validator2.Received(1).ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WithMultipleValidationErrors_ShouldAggregateErrors()
    {
        // Arrange
        var validator1 = Substitute.For<IValidator<ValidationTestRequest>>();
        validator1.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult(new[] { new ValidationFailure("Field1", "Error 1") }));

        var validator2 = Substitute.For<IValidator<ValidationTestRequest>>();
        validator2.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult(new[] { new ValidationFailure("Field2", "Error 2") }));

        var validators = new[] { validator1, validator2 };
        var behavior = new ValidationBehavior<ValidationTestRequest, string>(validators);
        var request = new ValidationTestRequest("");

        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        var act = () => behavior.Handle(request, next, CancellationToken.None);

        // Assert
        var exception = await act.Should().ThrowAsync<ValidationException>();
        exception.Which.Errors.Should().HaveCount(2);
        exception.Which.Errors.Should().ContainKey("Field1");
        exception.Which.Errors.Should().ContainKey("Field2");
    }

    [Fact]
    public async Task Handle_WithInvalidRequest_ShouldNotCallNext()
    {
        // Arrange
        var validator = Substitute.For<IValidator<ValidationTestRequest>>();
        var failures = new List<ValidationFailure>
        {
            new("Value", "Value is required")
        };
        validator.ValidateAsync(Arg.Any<ValidationContext<ValidationTestRequest>>(), Arg.Any<CancellationToken>())
            .Returns(new ValidationResult(failures));

        var validators = new[] { validator };
        var behavior = new ValidationBehavior<ValidationTestRequest, string>(validators);
        var request = new ValidationTestRequest("");
        var nextCalled = false;

        RequestHandlerDelegate<string> next = ct =>
        {
            nextCalled = true;
            return Task.FromResult("response");
        };

        // Act
        try
        {
            await behavior.Handle(request, next, CancellationToken.None);
        }
        catch (ValidationException)
        {
            // Expected
        }

        // Assert
        nextCalled.Should().BeFalse();
    }
}
