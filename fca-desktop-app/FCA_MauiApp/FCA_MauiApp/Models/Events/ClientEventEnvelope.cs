using System.Text.Json.Serialization;

namespace FCA_MauiApp.Models.Events;

/// <summary>
/// Envelope for client events to be published to Kafka.
/// This is the format expected by the backend consumer.
/// </summary>
public class ClientEventEnvelope
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; set; }

    [JsonPropertyName("entityId")]
    public Guid EntityId { get; set; }

    [JsonPropertyName("eventType")]
    public string EventType { get; set; } = string.Empty;

    [JsonPropertyName("userId")]
    public string UserId { get; set; } = string.Empty;

    [JsonPropertyName("tenantId")]
    public Guid TenantId { get; set; }

    [JsonPropertyName("clientId")]
    public Guid ClientId { get; set; }

    [JsonPropertyName("localSequence")]
    public long LocalSequence { get; set; }

    [JsonPropertyName("clientTimestamp")]
    public DateTime ClientTimestamp { get; set; }

    [JsonPropertyName("payload")]
    public string Payload { get; set; } = string.Empty;
}
