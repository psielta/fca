using System.Text.Json;
using Confluent.Kafka;
using FCA_MauiApp.Configuration;
using FCA_MauiApp.Models.Events;
using Serilog;

namespace FCA_MauiApp.Services.Kafka;

/// <summary>
/// Service for publishing events to Kafka.
/// </summary>
public class KafkaProducerService : IKafkaProducerService, IDisposable
{
    private readonly KafkaSettings _settings;
    private readonly IProducer<string, string>? _producer;
    private bool _disposed;

    public KafkaProducerService(KafkaSettings settings)
    {
        _settings = settings;

        if (!_settings.EnableKafkaProducer)
        {
            Log.Information("Kafka producer is disabled");
            return;
        }

        try
        {
            var config = new ProducerConfig
            {
                BootstrapServers = _settings.BootstrapServers,
                LingerMs = _settings.ProducerLingerMs,
                BatchSize = _settings.ProducerBatchSize,
                Acks = Acks.All,
                EnableIdempotence = true,
                MessageSendMaxRetries = 3,
                RetryBackoffMs = 100,
                ClientId = $"maui-producer-{Environment.MachineName}"
            };

            _producer = new ProducerBuilder<string, string>(config)
                .SetErrorHandler((_, error) =>
                {
                    Log.Error("Kafka producer error: {Error}", error.Reason);
                })
                .Build();

            Log.Information(
                "Kafka producer initialized. Bootstrap: {Servers}",
                _settings.BootstrapServers);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to initialize Kafka producer");
        }
    }

    public bool IsReady => _producer != null && _settings.EnableKafkaProducer;

    public async Task<bool> PublishAsync(ClientEventEnvelope envelope)
    {
        if (!IsReady)
        {
            Log.Warning("Kafka producer is not ready. Event {EventId} not published.", envelope.EventId);
            return false;
        }

        try
        {
            var topic = _settings.GetClientTopicName(envelope.TenantId);
            var key = envelope.EntityId.ToString();
            var value = JsonSerializer.Serialize(envelope);

            var message = new Message<string, string>
            {
                Key = key,
                Value = value,
                Timestamp = new Timestamp(envelope.ClientTimestamp)
            };

            var result = await _producer!.ProduceAsync(topic, message);

            Log.Debug(
                "Published event {EventId} ({EventType}) to {Topic} partition {Partition} offset {Offset}",
                envelope.EventId,
                envelope.EventType,
                topic,
                result.Partition.Value,
                result.Offset.Value);

            return true;
        }
        catch (ProduceException<string, string> ex)
        {
            Log.Error(ex, "Failed to publish event {EventId}: {Error}", envelope.EventId, ex.Error.Reason);
            return false;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Unexpected error publishing event {EventId}", envelope.EventId);
            return false;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            _producer?.Flush(TimeSpan.FromSeconds(10));
            _producer?.Dispose();
            Log.Information("Kafka producer disposed");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Error disposing Kafka producer");
        }
    }
}
