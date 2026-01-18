namespace TodoApp.Infrastructure.Messaging;

/// <summary>
/// Represents the origin of a client event being processed.
/// </summary>
public record ClientEventOrigin(Guid ClientId, Guid EventId);

/// <summary>
/// Provides ambient context for tracking the origin of client events.
/// Uses AsyncLocal to maintain context across async operations.
/// </summary>
public static class ClientEventContext
{
    private static readonly AsyncLocal<ClientEventOrigin?> _current = new();

    /// <summary>
    /// Gets or sets the current client event origin.
    /// This should be set when processing a client event and cleared afterward.
    /// </summary>
    public static ClientEventOrigin? Current
    {
        get => _current.Value;
        set => _current.Value = value;
    }
}
