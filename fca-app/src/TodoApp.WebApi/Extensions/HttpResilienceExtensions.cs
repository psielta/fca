using Microsoft.Extensions.Http.Resilience;
using Polly;

namespace TodoApp.WebApi.Extensions;

public static class HttpResilienceExtensions
{
    public static IServiceCollection AddResilientHttpClients(
        this IServiceCollection services, IConfiguration configuration)
    {
        // Resilient generic client (template for external services)
        services.AddHttpClient("ResilientClient")
            .AddStandardResilienceHandler(options =>
            {
                // Retry with exponential backoff + jitter
                options.Retry.MaxRetryAttempts = 3;
                options.Retry.Delay = TimeSpan.FromSeconds(1);
                options.Retry.BackoffType = DelayBackoffType.Exponential;
                options.Retry.UseJitter = true;

                // Circuit breaker
                options.CircuitBreaker.FailureRatio = 0.5;
                options.CircuitBreaker.SamplingDuration = TimeSpan.FromSeconds(60);
                options.CircuitBreaker.BreakDuration = TimeSpan.FromSeconds(30);

                // Timeout per attempt
                options.AttemptTimeout.Timeout = TimeSpan.FromSeconds(30);
            });

        return services;
    }
}
