using AutoMapper;
using FCA_MauiApp.Configuration;
using FCA_MauiApp.Data;
using FCA_MauiApp.Mapping;
using FCA_MauiApp.Services;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FCA_MauiApp.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAppServices(this IServiceCollection services, ApiSettings? apiSettings = null)
    {
        apiSettings ??= ApiSettings.Default;

        // Configuracao da API
        services.AddSingleton(apiSettings);

        // Database
        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite($"Data Source={DatabaseService.GetDatabasePath()}"));

        // AutoMapper
        var mapperConfig = new MapperConfiguration(cfg =>
        {
            cfg.AddProfile<MappingProfile>();
        });
        services.AddSingleton(mapperConfig.CreateMapper());

        // FluentValidation - registra todos os validators do assembly
        services.AddValidatorsFromAssemblyContaining<MappingProfile>();

        // Serilog
        services.AddLogging(loggingBuilder =>
        {
            loggingBuilder.AddSerilog(dispose: true);
        });

        // HttpClient para API
        services.AddHttpClient("FcaApi", client =>
        {
            client.BaseAddress = new Uri(apiSettings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(apiSettings.TimeoutSeconds);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        });

        // Registrar servicos da aplicacao
        services.AddSingleton<DatabaseService>();

        return services;
    }

    public static IServiceCollection AddApiClients(this IServiceCollection services)
    {
        // Registrar cliente da API gerado pelo NSwag
        services.AddHttpClient<ApiClient.IClient, ApiClient.Client>((serviceProvider, client) =>
        {
            var apiSettings = serviceProvider.GetRequiredService<ApiSettings>();
            client.BaseAddress = new Uri(apiSettings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(apiSettings.TimeoutSeconds);
        });

        return services;
    }
}
