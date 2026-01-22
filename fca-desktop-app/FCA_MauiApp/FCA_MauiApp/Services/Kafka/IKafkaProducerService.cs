using FCA_MauiApp.Models.Events;

namespace FCA_MauiApp.Services.Kafka;

/// <summary>
/// Service for publishing events to Kafka.
/// </summary>
public interface IKafkaProducerService
{
    /// <summary>
    /// Publishes a client event to the tenant-specific topic.
    /// </summary>
    /// <param name="envelope">Event envelope to publish.</param>
    /// <returns>True if published successfully, false otherwise.</returns>
    Task<bool> PublishAsync(ClientEventEnvelope envelope);

    /// <summary>
    /// Checks if the producer is ready and connected.
    /// </summary>
    bool IsReady { get; }
}
