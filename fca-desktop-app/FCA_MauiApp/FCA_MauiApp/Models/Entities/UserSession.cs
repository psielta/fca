namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents a user session persisted locally for offline access.
/// Contains authentication token and user information.
/// </summary>
public class UserSession
{
    public int Id { get; set; }
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Token { get; set; } = string.Empty;
    public string TokenType { get; set; } = "Bearer";
    public DateTimeOffset ExpiresAt { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    // Navigation properties
    public int? TenantDataId { get; set; }
    public TenantData? Tenant { get; set; }
    public ICollection<UserRole> Roles { get; set; } = new List<UserRole>();
    public ICollection<UserPermission> Permissions { get; set; } = new List<UserPermission>();
}
