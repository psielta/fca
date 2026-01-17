using TodoApp.WebApi.Configuration;
using TodoApp.WebApi.Middleware;

namespace TodoApp.WebApi.Extensions;

public static class SecurityExtensions
{
    public static IServiceCollection AddSecurityConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind settings
        services.Configure<CorsSettings>(
            configuration.GetSection(CorsSettings.SectionName));
        services.Configure<SecurityHeadersSettings>(
            configuration.GetSection(SecurityHeadersSettings.SectionName));

        // Configure CORS
        var corsSettings = configuration
            .GetSection(CorsSettings.SectionName)
            .Get<CorsSettings>() ?? new CorsSettings();

        services.AddCors(options =>
        {
            options.AddPolicy("DefaultPolicy", policy =>
            {
                if (corsSettings.AllowedOrigins.Length == 0 ||
                    corsSettings.AllowedOrigins.Contains("*"))
                {
                    policy.AllowAnyOrigin();
                }
                else
                {
                    policy.WithOrigins(corsSettings.AllowedOrigins);

                    if (corsSettings.AllowCredentials)
                    {
                        policy.AllowCredentials();
                    }
                }

                if (corsSettings.AllowedMethods.Length == 0 ||
                    corsSettings.AllowedMethods.Contains("*"))
                {
                    policy.AllowAnyMethod();
                }
                else
                {
                    policy.WithMethods(corsSettings.AllowedMethods);
                }

                if (corsSettings.AllowedHeaders.Length == 0 ||
                    corsSettings.AllowedHeaders.Contains("*"))
                {
                    policy.AllowAnyHeader();
                }
                else
                {
                    policy.WithHeaders(corsSettings.AllowedHeaders);
                }

                if (corsSettings.ExposedHeaders.Length > 0)
                {
                    policy.WithExposedHeaders(corsSettings.ExposedHeaders);
                }

                policy.SetPreflightMaxAge(TimeSpan.FromSeconds(corsSettings.MaxAgeSeconds));
            });
        });

        return services;
    }

    public static IApplicationBuilder UseSecurityConfiguration(
        this IApplicationBuilder app,
        IHostEnvironment environment)
    {
        // HTTPS Redirection (not in dev to facilitate testing)
        if (!environment.IsDevelopment())
        {
            app.UseHttpsRedirection();
            app.UseHsts();
        }

        // Security Headers
        app.UseSecurityHeaders();

        // CORS
        app.UseCors("DefaultPolicy");

        return app;
    }
}
