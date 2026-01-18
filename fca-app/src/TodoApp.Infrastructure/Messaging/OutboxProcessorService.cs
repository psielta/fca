using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TodoApp.Infrastructure.Data;

namespace TodoApp.Infrastructure.Messaging;

public class OutboxProcessorService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IKafkaProducerService _kafkaProducer;
    private readonly ILogger<OutboxProcessorService> _logger;
    private readonly TimeSpan _pollingInterval = TimeSpan.FromSeconds(1);
    private readonly int _batchSize = 100;

    public OutboxProcessorService(
        IServiceScopeFactory scopeFactory,
        IKafkaProducerService kafkaProducer,
        ILogger<OutboxProcessorService> logger)
    {
        _scopeFactory = scopeFactory;
        _kafkaProducer = kafkaProducer;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("OutboxProcessorService started");

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessOutboxMessagesAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error processing outbox messages");
            }

            await Task.Delay(_pollingInterval, stoppingToken);
        }

        _logger.LogInformation("OutboxProcessorService stopped");
    }

    private async Task ProcessOutboxMessagesAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var pendingMessages = await dbContext.IntegrationEventOutbox
            .Where(m => m.ProcessedAt == null && m.RetryCount < 5)
            .OrderBy(m => m.CreatedAt)
            .Take(_batchSize)
            .ToListAsync(ct);

        if (pendingMessages.Count == 0)
            return;

        _logger.LogDebug("Processing {Count} outbox messages", pendingMessages.Count);

        foreach (var message in pendingMessages)
        {
            try
            {
                var topic = $"todo-server-events.{message.TenantId}";

                await _kafkaProducer.ProduceAsync(
                    topic,
                    message.Id.ToString(),
                    message.Payload,
                    ct);

                message.ProcessedAt = DateTime.UtcNow;
                message.Error = null;

                _logger.LogInformation(
                    "Published {EventType} to {Topic}",
                    message.EventType,
                    topic);
            }
            catch (Exception ex)
            {
                message.RetryCount++;
                message.Error = ex.Message;

                _logger.LogWarning(ex,
                    "Failed to publish {EventType} (attempt {Attempt})",
                    message.EventType,
                    message.RetryCount);
            }
        }

        await dbContext.SaveChangesAsync(ct);
    }
}
