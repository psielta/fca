using Microsoft.Extensions.Options;
using TodoApp.WebApi.Configuration;

namespace TodoApp.WebApi.Middleware;

public class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;
    private readonly SecurityHeadersSettings _settings;

    public SecurityHeadersMiddleware(
        RequestDelegate next,
        IOptions<SecurityHeadersSettings> settings)
    {
        _next = next;
        _settings = settings.Value;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // X-Content-Type-Options - Prevents MIME-sniffing
        context.Response.Headers["X-Content-Type-Options"] = _settings.XContentTypeOptions;

        // X-Frame-Options - Prevents clickjacking
        context.Response.Headers["X-Frame-Options"] = _settings.XFrameOptions;

        // Referrer-Policy - Controls referrer information leakage
        context.Response.Headers["Referrer-Policy"] = _settings.ReferrerPolicy;

        // Permissions-Policy - Restricts browser features
        context.Response.Headers["Permissions-Policy"] = _settings.PermissionsPolicy;

        // Content-Security-Policy - Prevents XSS and content injection
        context.Response.Headers["Content-Security-Policy"] = _settings.ContentSecurityPolicy;

        // X-Permitted-Cross-Domain-Policies - Prevents Flash/PDF embedding
        context.Response.Headers["X-Permitted-Cross-Domain-Policies"] = "none";

        await _next(context);
    }
}

public static class SecurityHeadersMiddlewareExtensions
{
    public static IApplicationBuilder UseSecurityHeaders(this IApplicationBuilder app)
    {
        return app.UseMiddleware<SecurityHeadersMiddleware>();
    }
}
