namespace FCA_MauiApp.Services.Outbox;

/// <summary>
/// Background service that relays pending outbox events to Kafka.
/// </summary>
public interface IOutboxRelayService
{
    /// <summary>
    /// Starts the relay service.
    /// </summary>
    void Start();

    /// <summary>
    /// Stops the relay service.
    /// </summary>
    void Stop();

    /// <summary>
    /// Indicates if the relay service is running.
    /// </summary>
    bool IsRunning { get; }

    /// <summary>
    /// Forces an immediate relay attempt (useful for testing).
    /// </summary>
    Task RelayNowAsync();
}
