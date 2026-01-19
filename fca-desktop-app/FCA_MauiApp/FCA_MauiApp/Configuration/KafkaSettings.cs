namespace FCA_MauiApp.Configuration;

/// <summary>
/// Configuration settings for Kafka/Redpanda consumer and producer.
/// </summary>
public class KafkaSettings
{
    public const string DefaultBootstrapServers = "localhost:19092";
    public const string DefaultConsumerGroupPrefix = "maui-client";
    public const string DefaultTopicPrefix = "todo-server-events";
    public const string DefaultClientTopicPrefix = "todo-client-events";

    public string BootstrapServers { get; set; } = DefaultBootstrapServers;
    public string ConsumerGroupPrefix { get; set; } = DefaultConsumerGroupPrefix;
    public string TopicPrefix { get; set; } = DefaultTopicPrefix;
    public int ReconnectDelaySeconds { get; set; } = 5;
    public int SessionTimeoutMs { get; set; } = 45000;
    public bool EnableAutoCommit { get; set; } = true;
    public bool EnableKafkaConsumer { get; set; } = true;

    // Producer settings
    public string ClientTopicPrefix { get; set; } = DefaultClientTopicPrefix;
    public bool EnableKafkaProducer { get; set; } = true;
    public int ProducerLingerMs { get; set; } = 5;
    public int ProducerBatchSize { get; set; } = 16384;
    public int OutboxRelayIntervalSeconds { get; set; } = 5;

    public static KafkaSettings Default => new();

    /// <summary>
    /// Gets the full topic name for server events (consumer).
    /// </summary>
    public string GetTopicName(Guid tenantId) => $"{TopicPrefix}.{tenantId}";

    /// <summary>
    /// Gets the full topic name for client events (producer).
    /// </summary>
    public string GetClientTopicName(Guid tenantId) => $"{ClientTopicPrefix}.{tenantId}";

    /// <summary>
    /// Gets the consumer group ID for this client instance.
    /// </summary>
    public string GetConsumerGroupId() => $"{ConsumerGroupPrefix}-{Environment.MachineName}";
}
