using Confluent.Kafka;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace TodoApp.Infrastructure.Messaging;

public interface IKafkaProducerService : IDisposable
{
    Task<DeliveryResult<string, string>> ProduceAsync(
        string topic,
        string key,
        string value,
        CancellationToken ct = default);
}

public class KafkaProducerService : IKafkaProducerService
{
    private readonly IProducer<string, string> _producer;
    private readonly ILogger<KafkaProducerService> _logger;

    public KafkaProducerService(
        IConfiguration configuration,
        ILogger<KafkaProducerService> logger)
    {
        _logger = logger;

        var config = new ProducerConfig
        {
            BootstrapServers = configuration["Kafka:BootstrapServers"] ?? "localhost:19092",
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageSendMaxRetries = 3,
            RetryBackoffMs = 1000,
        };

        _producer = new ProducerBuilder<string, string>(config)
            .SetErrorHandler((_, e) => _logger.LogError("Kafka error: {Error}", e.Reason))
            .Build();
    }

    public async Task<DeliveryResult<string, string>> ProduceAsync(
        string topic,
        string key,
        string value,
        CancellationToken ct = default)
    {
        var message = new Message<string, string> { Key = key, Value = value };
        return await _producer.ProduceAsync(topic, message, ct);
    }

    public void Dispose()
    {
        _producer?.Flush(TimeSpan.FromSeconds(10));
        _producer?.Dispose();
    }
}
