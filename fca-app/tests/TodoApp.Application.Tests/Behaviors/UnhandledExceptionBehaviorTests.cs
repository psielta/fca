using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TodoApp.Application.Common.Behaviors;

namespace TodoApp.Application.Tests.Behaviors;

public record UnhandledExceptionTestRequest(string Value) : IRequest<string>;

public class UnhandledExceptionBehaviorTests
{
    private readonly ILogger<UnhandledExceptionBehavior<UnhandledExceptionTestRequest, string>> _logger;
    private readonly UnhandledExceptionBehavior<UnhandledExceptionTestRequest, string> _behavior;

    public UnhandledExceptionBehaviorTests()
    {
        _logger = Substitute.For<ILogger<UnhandledExceptionBehavior<UnhandledExceptionTestRequest, string>>>();
        _behavior = new UnhandledExceptionBehavior<UnhandledExceptionTestRequest, string>(_logger);
    }

    [Fact]
    public async Task Handle_WhenNoException_ShouldReturnResponse()
    {
        // Arrange
        var request = new UnhandledExceptionTestRequest("test");
        var expectedResponse = "response";

        RequestHandlerDelegate<string> next = ct => Task.FromResult(expectedResponse);

        // Act
        var result = await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        result.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task Handle_WhenExceptionThrown_ShouldLogError()
    {
        // Arrange
        var request = new UnhandledExceptionTestRequest("test");
        var exception = new InvalidOperationException("Test exception");

        RequestHandlerDelegate<string> next = ct => throw exception;

        // Act
        var act = () => _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        _logger.Received().Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Unhandled Exception")),
            exception,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Handle_WhenExceptionThrown_ShouldRethrowException()
    {
        // Arrange
        var request = new UnhandledExceptionTestRequest("test");
        var exception = new InvalidOperationException("Test exception");

        RequestHandlerDelegate<string> next = ct => throw exception;

        // Act
        var act = () => _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        var thrownException = await act.Should().ThrowAsync<InvalidOperationException>();
        thrownException.Which.Should().BeSameAs(exception);
    }

    [Fact]
    public async Task Handle_WhenExceptionThrown_ShouldNotSwallowException()
    {
        // Arrange
        var request = new UnhandledExceptionTestRequest("test");
        var exception = new ApplicationException("Application error");

        RequestHandlerDelegate<string> next = ct => throw exception;

        // Act
        var act = () => _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        await act.Should().ThrowAsync<ApplicationException>()
            .WithMessage("Application error");
    }

    [Fact]
    public async Task Handle_WhenNoException_ShouldNotLogError()
    {
        // Arrange
        var request = new UnhandledExceptionTestRequest("test");

        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        _logger.DidNotReceive().Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Any<object>(),
            Arg.Any<Exception>(),
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Handle_ShouldLogRequestNameInError()
    {
        // Arrange
        var request = new UnhandledExceptionTestRequest("test");
        var exception = new Exception("Error");

        RequestHandlerDelegate<string> next = ct => throw exception;

        // Act
        try
        {
            await _behavior.Handle(request, next, CancellationToken.None);
        }
        catch
        {
            // Expected
        }

        // Assert
        _logger.Received().Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("UnhandledExceptionTestRequest")),
            exception,
            Arg.Any<Func<object, Exception?, string>>());
    }
}
