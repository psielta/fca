using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;
using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Application.Common.Behaviors;

public class LoggingBehavior<TRequest, TResponse>(
    ILogger<LoggingBehavior<TRequest, TResponse>> logger,
    ICurrentUserService currentUserService,
    ICorrelationContext correlationContext)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var userId = currentUserService.UserId ?? "Anonymous";
        var correlationId = correlationContext.CorrelationId ?? "N/A";

        var stopwatch = Stopwatch.StartNew();

        logger.LogInformation(
            "Handling {RequestName} for user {UserId} [CorrelationId: {CorrelationId}]",
            requestName, userId, correlationId);

        var response = await next();

        stopwatch.Stop();

        logger.LogInformation(
            "Handled {RequestName} for user {UserId} in {ElapsedMs}ms [CorrelationId: {CorrelationId}]",
            requestName, userId, stopwatch.ElapsedMilliseconds, correlationId);

        return response;
    }
}
