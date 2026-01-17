using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NSubstitute;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Models;
using TodoApp.Domain.Exceptions;
using TodoApp.WebApi.Middleware;

namespace TodoApp.WebApi.Tests.Middleware;

public class GlobalExceptionMiddlewareTests
{
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;
    private readonly JsonSerializerOptions _jsonOptions;

    public GlobalExceptionMiddlewareTests()
    {
        _logger = Substitute.For<ILogger<GlobalExceptionMiddleware>>();
        _environment = Substitute.For<IHostEnvironment>();
        _environment.EnvironmentName.Returns("Production");

        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    private (GlobalExceptionMiddleware middleware, HttpContext context, MemoryStream responseBody) CreateTestContext(
        Exception exceptionToThrow)
    {
        var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;
        context.Request.Path = "/api/test";
        context.Items["CorrelationId"] = "test-correlation-id";
        context.TraceIdentifier = "test-trace-id";

        RequestDelegate next = _ => throw exceptionToThrow;
        var middleware = new GlobalExceptionMiddleware(next, _logger, _environment);

        return (middleware, context, responseBody);
    }

    private async Task<ApiProblemDetails> InvokeAndGetProblemDetails(
        GlobalExceptionMiddleware middleware,
        HttpContext context,
        MemoryStream responseBody)
    {
        await middleware.InvokeAsync(context);

        responseBody.Seek(0, SeekOrigin.Begin);
        var reader = new StreamReader(responseBody);
        var responseContent = await reader.ReadToEndAsync();

        return JsonSerializer.Deserialize<ApiProblemDetails>(responseContent, _jsonOptions)!;
    }

    [Fact]
    public async Task InvokeAsync_WithValidationException_Returns400WithValidationDetails()
    {
        // Arrange
        var validationErrors = new FluentValidation.Results.ValidationResult(new[]
        {
            new FluentValidation.Results.ValidationFailure("Email", "Email is required"),
            new FluentValidation.Results.ValidationFailure("Email", "Invalid email format"),
            new FluentValidation.Results.ValidationFailure("Password", "Password must be at least 8 characters")
        });
        var exception = new ValidationException(validationErrors.Errors);
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(400);
        context.Response.ContentType.Should().Be("application/problem+json; charset=utf-8");

        problemDetails.Status.Should().Be(400);
        problemDetails.Title.Should().Be("Validation Failed");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.ValidationFailed);
        problemDetails.CorrelationId.Should().Be("test-correlation-id");
        problemDetails.Instance.Should().Be("/api/test");
        problemDetails.Errors.Should().NotBeNull();
        problemDetails.Errors!["Email"].Should().HaveCount(2);
        problemDetails.Errors!["Password"].Should().HaveCount(1);
    }

    [Fact]
    public async Task InvokeAsync_WithNotFoundException_Returns404()
    {
        // Arrange
        var exception = new NotFoundException("TodoList", Guid.NewGuid());
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(404);

        problemDetails.Status.Should().Be(404);
        problemDetails.Title.Should().Be("Resource Not Found");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.NotFound);
        problemDetails.CorrelationId.Should().Be("test-correlation-id");
    }

    [Fact]
    public async Task InvokeAsync_WithConflictException_Returns409()
    {
        // Arrange
        var exception = new ConflictException("Resource already exists", ErrorCodes.AlreadyExists);
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(409);

        problemDetails.Status.Should().Be(409);
        problemDetails.Title.Should().Be("Conflict");
        problemDetails.Detail.Should().Be("Resource already exists");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.AlreadyExists);
        problemDetails.CorrelationId.Should().Be("test-correlation-id");
    }

    [Fact]
    public async Task InvokeAsync_WithForbiddenException_Returns403()
    {
        // Arrange
        var exception = new ForbiddenException("Access denied to this resource");
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(403);

        problemDetails.Status.Should().Be(403);
        problemDetails.Title.Should().Be("Forbidden");
        problemDetails.Detail.Should().Be("Access denied to this resource");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.Forbidden);
        problemDetails.CorrelationId.Should().Be("test-correlation-id");
    }

    [Fact]
    public async Task InvokeAsync_WithUnauthorizedAccessException_Returns401()
    {
        // Arrange
        var exception = new UnauthorizedAccessException();
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(401);

        problemDetails.Status.Should().Be(401);
        problemDetails.Title.Should().Be("Unauthorized");
        problemDetails.Detail.Should().Be("Authentication is required.");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task InvokeAsync_WithDomainException_Returns400()
    {
        // Arrange
        var exception = new DomainException("Business rule violated");
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(400);

        problemDetails.Status.Should().Be(400);
        problemDetails.Title.Should().Be("Domain Error");
        problemDetails.Detail.Should().Be("Business rule violated");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.DomainRuleViolation);
    }

    [Fact]
    public async Task InvokeAsync_WithUnknownExceptionInProduction_Returns500WithoutStackTrace()
    {
        // Arrange
        _environment.EnvironmentName.Returns("Production");
        var exception = new InvalidOperationException("Something went wrong internally");
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(500);

        problemDetails.Status.Should().Be(500);
        problemDetails.Title.Should().Be("Internal Server Error");
        problemDetails.Detail.Should().Be("An unexpected error occurred. Please try again later.");
        problemDetails.Detail.Should().NotContain("InvalidOperationException");
        problemDetails.Detail.Should().NotContain("Something went wrong internally");
        problemDetails.ErrorCode.Should().Be(ErrorCodes.InternalError);
    }

    [Fact]
    public async Task InvokeAsync_WithUnknownExceptionInDevelopment_Returns500WithStackTrace()
    {
        // Arrange
        var devEnvironment = Substitute.For<IHostEnvironment>();
        devEnvironment.EnvironmentName.Returns("Development");

        var exception = new InvalidOperationException("Something went wrong internally");
        var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;
        context.Request.Path = "/api/test";
        context.Items["CorrelationId"] = "test-correlation-id";
        context.TraceIdentifier = "test-trace-id";

        RequestDelegate next = _ => throw exception;
        var middleware = new GlobalExceptionMiddleware(next, _logger, devEnvironment);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        context.Response.StatusCode.Should().Be(500);

        problemDetails.Status.Should().Be(500);
        problemDetails.Title.Should().Be("Internal Server Error");
        problemDetails.Detail.Should().Contain("InvalidOperationException");
        problemDetails.Detail.Should().Contain("Something went wrong internally");
    }

    [Fact]
    public async Task InvokeAsync_SetsContentTypeToApplicationProblemJson()
    {
        // Arrange
        var exception = new NotFoundException("Test resource not found");
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.ContentType.Should().Be("application/problem+json; charset=utf-8");
    }

    [Fact]
    public async Task InvokeAsync_IncludesTimestampInResponse()
    {
        // Arrange
        var exception = new NotFoundException("Test");
        var (middleware, context, responseBody) = CreateTestContext(exception);
        var beforeInvoke = DateTime.UtcNow;

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);
        var afterInvoke = DateTime.UtcNow;

        // Assert
        problemDetails.Timestamp.Should().BeOnOrAfter(beforeInvoke);
        problemDetails.Timestamp.Should().BeOnOrBefore(afterInvoke);
    }

    [Fact]
    public async Task InvokeAsync_IncludesTraceIdInResponse()
    {
        // Arrange
        var exception = new NotFoundException("Test");
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        problemDetails.TraceId.Should().Be("test-trace-id");
    }

    [Fact]
    public async Task InvokeAsync_WhenNoCorrelationId_ResponseStillReturned()
    {
        // Arrange
        var exception = new NotFoundException("Test");
        var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;
        context.Request.Path = "/api/test";
        // Not setting CorrelationId

        RequestDelegate next = _ => throw exception;
        var middleware = new GlobalExceptionMiddleware(next, _logger, _environment);

        // Act
        var problemDetails = await InvokeAndGetProblemDetails(middleware, context, responseBody);

        // Assert
        problemDetails.Should().NotBeNull();
        problemDetails.CorrelationId.Should().BeNull();
    }

    [Fact]
    public async Task InvokeAsync_WhenNoException_PassesThroughSuccessfully()
    {
        // Arrange
        var responseBody = new MemoryStream();
        var context = new DefaultHttpContext();
        context.Response.Body = responseBody;

        RequestDelegate next = ctx =>
        {
            ctx.Response.StatusCode = 200;
            return Task.CompletedTask;
        };
        var middleware = new GlobalExceptionMiddleware(next, _logger, _environment);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        context.Response.StatusCode.Should().Be(200);
    }

    [Fact]
    public async Task InvokeAsync_LogsErrorWithCorrelationIdAndTraceId()
    {
        // Arrange
        var exception = new InvalidOperationException("Test error");
        var (middleware, context, responseBody) = CreateTestContext(exception);

        // Act
        await middleware.InvokeAsync(context);

        // Assert
        _logger.Received(1).Log(
            LogLevel.Error,
            Arg.Any<EventId>(),
            Arg.Is<object>(o => o.ToString()!.Contains("CorrelationId")),
            exception,
            Arg.Any<Func<object, Exception?, string>>());
    }
}
