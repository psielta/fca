using FluentAssertions;
using MediatR;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TodoApp.Application.Common.Behaviors;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Tests.Behaviors;

public record LoggingTestRequest(string Value) : IRequest<string>;

public class LoggingBehaviorTests
{
    private readonly ILogger<LoggingBehavior<LoggingTestRequest, string>> _logger;
    private readonly ICurrentUserService _currentUserService;
    private readonly ICorrelationContext _correlationContext;
    private readonly LoggingBehavior<LoggingTestRequest, string> _behavior;

    public LoggingBehaviorTests()
    {
        _logger = Substitute.For<ILogger<LoggingBehavior<LoggingTestRequest, string>>>();
        _currentUserService = Substitute.For<ICurrentUserService>();
        _correlationContext = Substitute.For<ICorrelationContext>();
        _behavior = new LoggingBehavior<LoggingTestRequest, string>(_logger, _currentUserService, _correlationContext);
    }

    [Fact]
    public async Task Handle_ShouldLogRequestStart()
    {
        // Arrange
        var userId = "user-123";
        var correlationId = "corr-456";
        _currentUserService.UserId.Returns(userId);
        _correlationContext.CorrelationId.Returns(correlationId);

        var request = new LoggingTestRequest("test");
        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        _logger.Received().Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Handling") && o.ToString()!.Contains("TestRequest")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Handle_ShouldLogRequestEnd()
    {
        // Arrange
        var userId = "user-123";
        var correlationId = "corr-456";
        _currentUserService.UserId.Returns(userId);
        _correlationContext.CorrelationId.Returns(correlationId);

        var request = new LoggingTestRequest("test");
        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        _logger.Received().Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Handled") && o.ToString()!.Contains("TestRequest")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Handle_WithAnonymousUser_ShouldLogAnonymous()
    {
        // Arrange
        _currentUserService.UserId.Returns((string?)null);
        _correlationContext.CorrelationId.Returns("corr-456");

        var request = new LoggingTestRequest("test");
        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        _logger.Received().Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("Anonymous")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Handle_WithNoCorrelationId_ShouldLogNA()
    {
        // Arrange
        _currentUserService.UserId.Returns("user-123");
        _correlationContext.CorrelationId.Returns((string?)null);

        var request = new LoggingTestRequest("test");
        RequestHandlerDelegate<string> next = ct => Task.FromResult("response");

        // Act
        await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        _logger.Received().Log(
            LogLevel.Information,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("N/A")),
            null,
            Arg.Any<Func<object, Exception?, string>>());
    }

    [Fact]
    public async Task Handle_ShouldReturnResponseFromNext()
    {
        // Arrange
        _currentUserService.UserId.Returns("user-123");
        _correlationContext.CorrelationId.Returns("corr-456");

        var request = new LoggingTestRequest("test");
        var expectedResponse = "expected-response";
        RequestHandlerDelegate<string> next = ct => Task.FromResult(expectedResponse);

        // Act
        var result = await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        result.Should().Be(expectedResponse);
    }

    [Fact]
    public async Task Handle_ShouldCallNext()
    {
        // Arrange
        _currentUserService.UserId.Returns("user-123");
        _correlationContext.CorrelationId.Returns("corr-456");

        var request = new LoggingTestRequest("test");
        var nextCalled = false;

        RequestHandlerDelegate<string> next = ct =>
        {
            nextCalled = true;
            return Task.FromResult("response");
        };

        // Act
        await _behavior.Handle(request, next, CancellationToken.None);

        // Assert
        nextCalled.Should().BeTrue();
    }
}
