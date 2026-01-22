namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Stores client-specific settings, including the unique client ID
/// and the last used local sequence number for events.
/// </summary>
public class ClientSettings
{
    /// <summary>
    /// Primary key - always 1 (single row pattern).
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Unique identifier for this client/device installation.
    /// Generated once and persisted.
    /// </summary>
    public Guid ClientId { get; set; }

    /// <summary>
    /// Last used local sequence number.
    /// Incremented for each new event.
    /// </summary>
    public long LastLocalSequence { get; set; }

    /// <summary>
    /// Timestamp when this client was first initialized.
    /// </summary>
    public DateTime CreatedAt { get; set; }
}
