namespace FCA_MauiApp.Services.Sync;

/// <summary>
/// Interface for processing Kafka events and syncing todos locally.
/// </summary>
public interface ITodoSyncService
{
    /// <summary>
    /// Processes a Kafka event JSON message and persists changes to the local database.
    /// Handles deduplication using EventId.
    /// </summary>
    /// <param name="eventJson">The JSON string of the integration event.</param>
    /// <returns>True if the event was processed, false if it was a duplicate.</returns>
    Task<bool> ProcessEventAsync(string eventJson);
}
