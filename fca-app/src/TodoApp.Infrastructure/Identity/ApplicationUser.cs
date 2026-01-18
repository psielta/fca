using Microsoft.AspNetCore.Identity;
using TodoApp.Domain.Entities;

namespace TodoApp.Infrastructure.Identity;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Guid TenantId { get; set; }
    public Tenant Tenant { get; set; } = null!;
}
