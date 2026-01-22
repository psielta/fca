namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Tracks processed Kafka events for deduplication.
/// </summary>
public class ProcessedEvent
{
    public Guid EventId { get; set; }
    public string EventType { get; set; } = string.Empty;
    public DateTime ProcessedAt { get; set; }
}
