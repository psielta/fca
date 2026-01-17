using Asp.Versioning;

namespace TodoApp.WebApi.Extensions;

public static class ApiVersioningExtensions
{
    public static readonly ApiVersion CurrentVersion = new(1, 0);

    public static IServiceCollection AddApiVersioningConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = CurrentVersion;
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ReportApiVersions = true;
            options.ApiVersionReader = new UrlSegmentApiVersionReader();
        })
        .AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'VVV";
            options.SubstituteApiVersionInUrl = true;
        });

        return services;
    }
}
