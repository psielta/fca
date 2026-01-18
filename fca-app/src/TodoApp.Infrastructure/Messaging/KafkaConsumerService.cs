using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace TodoApp.Infrastructure.Messaging;

public class KafkaConsumerService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<KafkaConsumerService> _logger;
    private IConsumer<string, string>? _consumer;

    public KafkaConsumerService(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<KafkaConsumerService> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("KafkaConsumerService starting...");

        var bootstrapServers = _configuration["Kafka:BootstrapServers"] ?? "localhost:19092";

        var config = new ConsumerConfig
        {
            BootstrapServers = bootstrapServers,
            GroupId = _configuration["Kafka:ConsumerGroupId"] ?? "backend-consumer-group",
            AutoOffsetReset = AutoOffsetReset.Earliest,
            EnableAutoCommit = false,
            // Ensure we process messages in order
            EnablePartitionEof = false,
            // For development, allow subscribing to non-existent topics
            AllowAutoCreateTopics = true
        };

        try
        {
            _consumer = new ConsumerBuilder<string, string>(config)
                .SetErrorHandler((_, e) =>
                {
                    if (e.IsFatal)
                        _logger.LogError("Kafka fatal error: {Reason}", e.Reason);
                    else
                        _logger.LogWarning("Kafka error: {Reason}", e.Reason);
                })
                .SetLogHandler((_, log) =>
                {
                    _logger.LogDebug("Kafka log [{Level}]: {Message}", log.Level, log.Message);
                })
                .Build();

            // Subscribe using regex pattern for all tenant topics
            _consumer.Subscribe("^todo-client-events\\..*");

            _logger.LogInformation(
                "KafkaConsumerService subscribed to pattern 'todo-client-events.*' on {Servers}",
                bootstrapServers);

            await ConsumeMessagesAsync(stoppingToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "KafkaConsumerService failed to start");
        }
        finally
        {
            _consumer?.Close();
            _consumer?.Dispose();
            _logger.LogInformation("KafkaConsumerService stopped");
        }
    }

    private async Task ConsumeMessagesAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var result = _consumer!.Consume(TimeSpan.FromMilliseconds(100));

                if (result == null)
                    continue;

                _logger.LogDebug(
                    "Received message from {Topic} partition {Partition} offset {Offset}",
                    result.Topic,
                    result.Partition.Value,
                    result.Offset.Value);

                using var scope = _scopeFactory.CreateScope();
                var processor = scope.ServiceProvider.GetRequiredService<ClientEventProcessor>();

                try
                {
                    await processor.ProcessAsync(result.Message.Value, stoppingToken);

                    // Commit offset only after successful processing
                    _consumer.Commit(result);

                    _logger.LogDebug(
                        "Committed offset {Offset} for {Topic}",
                        result.Offset.Value,
                        result.Topic);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "Error processing message from {Topic} at offset {Offset}. Message will be retried.",
                        result.Topic,
                        result.Offset.Value);

                    // Don't commit - message will be reprocessed
                    // Add a small delay to avoid tight loop on persistent errors
                    await Task.Delay(1000, stoppingToken);
                }
            }
            catch (ConsumeException ex)
            {
                _logger.LogError(ex, "Kafka consume error: {Reason}", ex.Error.Reason);

                // Add delay before retrying on consume errors
                await Task.Delay(1000, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                // Normal shutdown
                break;
            }
        }
    }

    public override void Dispose()
    {
        _consumer?.Dispose();
        base.Dispose();
    }
}
