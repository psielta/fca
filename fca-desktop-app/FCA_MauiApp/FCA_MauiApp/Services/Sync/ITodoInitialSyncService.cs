namespace FCA_MauiApp.Services.Sync;

/// <summary>
/// Interface for initial synchronization of todos from REST API to local database.
/// Used when the app starts with an empty/deleted database but valid session.
/// </summary>
public interface ITodoInitialSyncService
{
    /// <summary>
    /// Synchronizes all todo data from the server to the local database.
    /// Uses upsert to avoid duplicates (data may already exist from Kafka).
    /// </summary>
    /// <param name="ct">Cancellation token.</param>
    /// <returns>Result indicating success/failure and counts of synced items.</returns>
    Task<SyncResult> SyncAllAsync(CancellationToken ct = default);
}

/// <summary>
/// Result of an initial sync operation.
/// </summary>
/// <param name="Success">Whether the sync completed successfully.</param>
/// <param name="ListsSynced">Number of todo lists synced.</param>
/// <param name="ItemsSynced">Number of todo items synced.</param>
/// <param name="ErrorMessage">Error message if sync failed.</param>
public record SyncResult(bool Success, int ListsSynced, int ItemsSynced, string? ErrorMessage = null);
