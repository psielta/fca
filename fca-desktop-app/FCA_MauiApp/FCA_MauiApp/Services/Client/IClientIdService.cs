namespace FCA_MauiApp.Services.Client;

/// <summary>
/// Service for managing the unique client ID and local sequence numbers.
/// </summary>
public interface IClientIdService
{
    /// <summary>
    /// Gets the unique client ID for this device/installation.
    /// Creates one if it doesn't exist.
    /// </summary>
    Task<Guid> GetClientIdAsync();

    /// <summary>
    /// Gets the next local sequence number for event ordering.
    /// Thread-safe and guaranteed to be unique.
    /// Uses in-memory counter to avoid database locks.
    /// </summary>
    Task<long> GetNextSequenceAsync();

    /// <summary>
    /// Initializes the client ID and sequence from the database.
    /// Call this at app startup before any transactions.
    /// </summary>
    Task InitializeAsync();

    /// <summary>
    /// Persists the current sequence to the database.
    /// Call this at app shutdown to save progress.
    /// </summary>
    Task PersistSequenceAsync();
}
