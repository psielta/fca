using AutoMapper;
using FCA_MauiApp.Configuration;
using FCA_MauiApp.Data;
using FCA_MauiApp.Mapping;
using FCA_MauiApp.Services;
using FCA_MauiApp.Services.Auth;
using FCA_MauiApp.Services.Client;
using FCA_MauiApp.Services.Connectivity;
using FCA_MauiApp.Services.Kafka;
using FCA_MauiApp.Services.Outbox;
using FCA_MauiApp.Services.Session;
using FCA_MauiApp.Services.Sync;
using FCA_MauiApp.Services.Todo;
using FCA_MauiApp.ViewModels;
using FCA_MauiApp.Pages;
using FCA_MauiApp.Pages.Admin;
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

        // Database with factory for multi-threaded access
        // WAL mode is enabled via SqliteWalInterceptor to allow concurrent reads/writes
        var connectionString = $"Data Source={DatabaseService.GetDatabasePath()}";
        var walInterceptor = new SqliteWalInterceptor();

        services.AddDbContext<AppDbContext>(options =>
            options.UseSqlite(connectionString)
                   .AddInterceptors(walInterceptor));

        services.AddDbContextFactory<AppDbContext>(options =>
            options.UseSqlite(connectionString)
                   .AddInterceptors(walInterceptor), ServiceLifetime.Singleton);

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

        // Session service (singleton to maintain session state)
        services.AddSingleton<ISessionService, SessionService>();

        // ViewModels
        services.AddTransient<LoginViewModel>();
        services.AddTransient<RegisterViewModel>();
        services.AddSingleton<AdminLayoutViewModel>();
        services.AddTransient<DashboardViewModel>();
        services.AddTransient<TodoListsViewModel>();
        services.AddTransient<TodoListDetailViewModel>();

        // Pages
        services.AddTransient<LoginPage>();
        services.AddTransient<RegisterPage>();
        services.AddTransient<DashboardPage>();
        services.AddTransient<TodoListsPage>();
        services.AddTransient<TodoListDetailPage>();

        return services;
    }

    public static IServiceCollection AddApiClients(this IServiceCollection services)
    {
        // Register the authenticated HTTP handler
        services.AddTransient<AuthenticatedHttpClientHandler>();

        // Register named HttpClient with authenticated handler
        services.AddHttpClient("AuthenticatedApi", (serviceProvider, client) =>
        {
            var apiSettings = serviceProvider.GetRequiredService<ApiSettings>();
            client.BaseAddress = new Uri(apiSettings.BaseUrl);
            client.Timeout = TimeSpan.FromSeconds(apiSettings.TimeoutSeconds);
        })
        .AddHttpMessageHandler<AuthenticatedHttpClientHandler>();

        // Register IClient with factory to provide baseUrl parameter
        services.AddTransient<ApiClient.IClient>(serviceProvider =>
        {
            var apiSettings = serviceProvider.GetRequiredService<ApiSettings>();
            var httpClientFactory = serviceProvider.GetRequiredService<IHttpClientFactory>();
            var httpClient = httpClientFactory.CreateClient("AuthenticatedApi");
            return new ApiClient.Client(apiSettings.BaseUrl, httpClient);
        });

        // Auth service (depends on IClient, so must be registered after IClient)
        services.AddSingleton<IAuthService, AuthService>();

        return services;
    }

    public static IServiceCollection AddKafkaServices(this IServiceCollection services, KafkaSettings? kafkaSettings = null)
    {
        kafkaSettings ??= KafkaSettings.Default;

        // Kafka configuration
        services.AddSingleton(kafkaSettings);

        // Todo sync service (scoped because it uses DbContext)
        services.AddScoped<ITodoSyncService, TodoSyncService>();

        // Initial sync service for REST API sync after login
        services.AddScoped<ITodoInitialSyncService, TodoInitialSyncService>();

        // Kafka consumer service (singleton because it's a background service)
        services.AddSingleton<KafkaConsumerService>();
        services.AddSingleton<IKafkaConsumerService>(sp => sp.GetRequiredService<KafkaConsumerService>());

        // Kafka producer service
        services.AddSingleton<IKafkaProducerService, KafkaProducerService>();

        return services;
    }

    public static IServiceCollection AddOutboxServices(this IServiceCollection services)
    {
        // Connectivity service for monitoring online/offline status
        services.AddSingleton<IConnectivityService, ConnectivityService>();

        // Client ID service for unique device identification
        services.AddSingleton<IClientIdService, ClientIdService>();

        // Outbox service for managing outbox events
        services.AddSingleton<IOutboxService, OutboxService>();

        // Outbox relay service (background service)
        services.AddSingleton<OutboxRelayService>();
        services.AddSingleton<IOutboxRelayService>(sp => sp.GetRequiredService<OutboxRelayService>());

        // Todo service with outbox pattern
        services.AddScoped<ITodoService, TodoService>();

        return services;
    }
}
