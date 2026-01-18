using Confluent.Kafka;
using MassTransit;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Testcontainers.PostgreSql;
using TodoApp.Infrastructure.Data;
using TodoApp.Infrastructure.Data.Interceptors;
using TodoApp.Infrastructure.Messaging;

namespace TodoApp.IntegrationTests.Fixtures;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer _dbContainer = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("todoapp_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureTestServices(services =>
        {
            // Remove MassTransit services completely and replace with test harness
            var massTransitDescriptors = services
                .Where(d => d.ServiceType.FullName?.Contains("MassTransit") == true)
                .ToList();
            foreach (var descriptor in massTransitDescriptors)
            {
                services.Remove(descriptor);
            }

            // Remove existing DbContext registration
            services.RemoveAll(typeof(DbContextOptions<ApplicationDbContext>));

            // Register interceptors (same as production)
            services.RemoveAll<SoftDeleteInterceptor>();
            services.RemoveAll<AuditableEntityInterceptor>();
            services.RemoveAll<IntegrationEventOutboxInterceptor>();
            services.AddScoped<SoftDeleteInterceptor>();
            services.AddScoped<AuditableEntityInterceptor>();
            services.AddScoped<IntegrationEventOutboxInterceptor>();

            // Add DbContext with test container connection string and interceptors
            services.AddDbContext<ApplicationDbContext>((sp, options) =>
            {
                options.AddInterceptors(
                    sp.GetRequiredService<SoftDeleteInterceptor>(),
                    sp.GetRequiredService<AuditableEntityInterceptor>(),
                    sp.GetRequiredService<IntegrationEventOutboxInterceptor>());
                options.UseNpgsql(_dbContainer.GetConnectionString());
            });

            // Add MassTransit test harness (in-memory, no Kafka)
            services.AddMassTransitTestHarness();

            // Replace IKafkaProducerService with a no-op version for testing
            services.RemoveAll<IKafkaProducerService>();
            services.AddSingleton<IKafkaProducerService, NoOpKafkaProducerService>();

            // Remove OutboxProcessorService in tests (we don't want background processing)
            var outboxProcessorDescriptor = services
                .FirstOrDefault(d => d.ImplementationType == typeof(OutboxProcessorService));
            if (outboxProcessorDescriptor != null)
            {
                services.Remove(outboxProcessorDescriptor);
            }

            // Remove KafkaConsumerService in tests (we don't want Kafka consumer running)
            var kafkaConsumerDescriptor = services
                .FirstOrDefault(d => d.ImplementationType == typeof(KafkaConsumerService));
            if (kafkaConsumerDescriptor != null)
            {
                services.Remove(kafkaConsumerDescriptor);
            }

            // Ensure database is created, migrated and seeded
            var sp = services.BuildServiceProvider();
            using var scope = sp.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            db.Database.Migrate();

            // Seed the database with test data
            var initializer = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitializer>();
            initializer.SeedAsync().GetAwaiter().GetResult();
        });
    }

    public async Task InitializeAsync()
    {
        await _dbContainer.StartAsync();
    }

    public new async Task DisposeAsync()
    {
        await _dbContainer.StopAsync();
        await base.DisposeAsync();
    }
}

public class NoOpKafkaProducerService : IKafkaProducerService
{
    public Task<DeliveryResult<string, string>> ProduceAsync(
        string topic,
        string key,
        string value,
        CancellationToken ct = default)
    {
        return Task.FromResult(new DeliveryResult<string, string>
        {
            Topic = topic,
            Partition = new Partition(0),
            Offset = new Offset(0),
            Message = new Message<string, string> { Key = key, Value = value }
        });
    }

    public void Dispose()
    {
    }
}
