namespace FCA_MauiApp.Services.Kafka;

/// <summary>
/// Interface for the Kafka consumer background service.
/// </summary>
public interface IKafkaConsumerService
{
    /// <summary>
    /// Indicates whether the consumer is currently connected to Kafka.
    /// </summary>
    bool IsConnected { get; }

    /// <summary>
    /// Gets the current topic being consumed.
    /// </summary>
    string? CurrentTopic { get; }

    /// <summary>
    /// Event raised when connection status changes.
    /// </summary>
    event EventHandler<bool>? ConnectionStatusChanged;
}
