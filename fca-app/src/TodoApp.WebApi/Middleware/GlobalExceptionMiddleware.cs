using System.Diagnostics;
using System.Text.Json;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Models;
using TodoApp.Domain.Exceptions;

namespace TodoApp.WebApi.Middleware;

public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString();
        var traceId = Activity.Current?.Id ?? context.TraceIdentifier;

        _logger.LogError(exception,
            "Unhandled exception occurred. CorrelationId: {CorrelationId}, TraceId: {TraceId}",
            correlationId, traceId);

        var problemDetails = CreateProblemDetails(context, exception, correlationId, traceId);

        context.Response.StatusCode = problemDetails.Status;
        context.Response.ContentType = "application/problem+json; charset=utf-8";

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        };

        var json = JsonSerializer.Serialize(problemDetails, options);
        await context.Response.WriteAsync(json);
    }

    private ApiProblemDetails CreateProblemDetails(
        HttpContext context,
        Exception exception,
        string? correlationId,
        string? traceId)
    {
        var problemDetails = exception switch
        {
            ValidationException validationEx => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Validation Failed",
                Status = StatusCodes.Status400BadRequest,
                Detail = "One or more validation errors occurred.",
                ErrorCode = ErrorCodes.ValidationFailed,
                Errors = validationEx.Errors
            },

            NotFoundException notFoundEx => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.4",
                Title = "Resource Not Found",
                Status = StatusCodes.Status404NotFound,
                Detail = notFoundEx.Message,
                ErrorCode = ErrorCodes.NotFound
            },

            InvalidReferenceException invalidRefEx => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc4918#section-11.2",
                Title = "Invalid Reference",
                Status = StatusCodes.Status422UnprocessableEntity,
                Detail = invalidRefEx.Message,
                ErrorCode = ErrorCodes.InvalidReference
            },

            ConflictException conflictEx => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.8",
                Title = "Conflict",
                Status = StatusCodes.Status409Conflict,
                Detail = conflictEx.Message,
                ErrorCode = conflictEx.ErrorCode
            },

            ForbiddenException forbiddenEx => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.3",
                Title = "Forbidden",
                Status = StatusCodes.Status403Forbidden,
                Detail = forbiddenEx.Message,
                ErrorCode = forbiddenEx.ErrorCode
            },

            UnauthorizedAccessException => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7235#section-3.1",
                Title = "Unauthorized",
                Status = StatusCodes.Status401Unauthorized,
                Detail = "Authentication is required.",
                ErrorCode = ErrorCodes.Unauthorized
            },

            DomainException domainEx => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1",
                Title = "Domain Error",
                Status = StatusCodes.Status400BadRequest,
                Detail = domainEx.Message,
                ErrorCode = ErrorCodes.DomainRuleViolation
            },

            _ => new ApiProblemDetails
            {
                Type = "https://tools.ietf.org/html/rfc7231#section-6.6.1",
                Title = "Internal Server Error",
                Status = StatusCodes.Status500InternalServerError,
                Detail = _environment.IsDevelopment()
                    ? exception.ToString()
                    : "An unexpected error occurred. Please try again later.",
                ErrorCode = ErrorCodes.InternalError
            }
        };

        // Common traceability fields
        problemDetails.Instance = context.Request.Path;
        problemDetails.CorrelationId = correlationId;
        problemDetails.TraceId = traceId;
        problemDetails.Timestamp = DateTime.UtcNow;

        return problemDetails;
    }
}

public static class GlobalExceptionMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GlobalExceptionMiddleware>();
    }
}
