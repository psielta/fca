using System.Text.Json.Serialization;

namespace FCA_MauiApp.Models.Events;

/// <summary>
/// Base record for all integration events from Kafka.
/// </summary>
public record IntegrationEventBase
{
    [JsonPropertyName("eventId")]
    public Guid EventId { get; init; }

    [JsonPropertyName("occurredOn")]
    public DateTime OccurredOn { get; init; }

    [JsonPropertyName("eventType")]
    public string EventType { get; init; } = string.Empty;

    [JsonPropertyName("tenantId")]
    public Guid TenantId { get; init; }

    [JsonPropertyName("originClientId")]
    public Guid? OriginClientId { get; init; }

    [JsonPropertyName("originEventId")]
    public Guid? OriginEventId { get; init; }
}
