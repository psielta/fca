namespace FCA_MauiApp.Models.Entities;

/// <summary>
/// Represents a role assigned to a user session.
/// </summary>
public class UserRole
{
    public int Id { get; set; }
    public string RoleName { get; set; } = string.Empty;
    public int UserSessionId { get; set; }
    public UserSession UserSession { get; set; } = null!;
}
