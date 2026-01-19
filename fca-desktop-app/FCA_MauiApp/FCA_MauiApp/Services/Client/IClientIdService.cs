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
    /// </summary>
    Task<long> GetNextSequenceAsync();
}
