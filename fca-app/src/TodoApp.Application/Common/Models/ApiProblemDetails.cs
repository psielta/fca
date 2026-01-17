namespace TodoApp.Application.Common.Models;

/// <summary>
/// RFC 7807 Problem Details with extensions for traceability.
/// </summary>
public class ApiProblemDetails
{
    public string Type { get; set; } = "about:blank";
    public string Title { get; set; } = string.Empty;
    public int Status { get; set; }
    public string? Detail { get; set; }
    public string? Instance { get; set; }

    // Extensions for traceability
    public string? ErrorCode { get; set; }
    public string? CorrelationId { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    public string? TraceId { get; set; }

    // For validation errors
    public IDictionary<string, string[]>? Errors { get; set; }
}
