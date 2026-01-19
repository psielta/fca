using System.Security.Claims;
using System.Threading.RateLimiting;

namespace TodoApp.WebApi.Extensions;

public static class RateLimitingExtensions
{
    public const string AuthenticatedPolicy = "authenticated";
    public const string AnonymousPolicy = "anonymous";

    public static IServiceCollection AddRateLimitingConfiguration(
        this IServiceCollection services, IConfiguration configuration)
    {
        var enableRateLimiting = configuration.GetValue("RateLimiting:EnableRateLimiting", true);

        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

            // Disable rate limiting when configured (e.g., for testing)
            if (!enableRateLimiting)
            {
                options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(_ =>
                    RateLimitPartition.GetNoLimiter("disabled"));

                // Still register policies (with no-op limiters) to avoid "policy not found" errors
                options.AddPolicy(AuthenticatedPolicy, _ =>
                    RateLimitPartition.GetNoLimiter<string>("disabled"));
                options.AddPolicy(AnonymousPolicy, _ =>
                    RateLimitPartition.GetNoLimiter<string>("disabled"));
                return;
            }
            options.OnRejected = async (context, ct) =>
            {
                context.HttpContext.Response.Headers.RetryAfter = "60";
                await context.HttpContext.Response.WriteAsJsonAsync(new
                {
                    type = "https://tools.ietf.org/html/rfc6585#section-4",
                    title = "Too Many Requests",
                    status = 429
                }, ct);
            };

            // Policy for authenticated users (by userId)
            options.AddPolicy(AuthenticatedPolicy, context =>
            {
                var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                return RateLimitPartition.GetSlidingWindowLimiter(
                    userId ?? "anonymous",
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = userId != null ? 1000 : 100,
                        Window = TimeSpan.FromSeconds(60),
                        SegmentsPerWindow = 6
                    });
            });

            // Policy for anonymous endpoints (by IP)
            options.AddPolicy(AnonymousPolicy, context =>
            {
                var ip = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
                return RateLimitPartition.GetSlidingWindowLimiter(ip,
                    _ => new SlidingWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromSeconds(60),
                        SegmentsPerWindow = 6
                    });
            });
        });

        return services;
    }

    public static IApplicationBuilder UseRateLimitingConfiguration(this IApplicationBuilder app)
        => app.UseRateLimiter();
}
