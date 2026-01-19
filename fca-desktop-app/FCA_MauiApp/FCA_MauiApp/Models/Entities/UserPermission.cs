namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents a permission assigned to a user session.
/// </summary>
public class UserPermission
{
    public int Id { get; set; }
    public string PermissionKey { get; set; } = string.Empty;
    public int UserSessionId { get; set; }
    public UserSession UserSession { get; set; } = null!;
}
