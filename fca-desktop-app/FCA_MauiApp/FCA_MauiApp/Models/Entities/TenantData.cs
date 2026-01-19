namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents tenant information persisted locally for offline access.
/// </summary>
public class TenantData
{
    public int Id { get; set; }
    public Guid TenantId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
}
