using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using TodoApp.Application.Common.Authorization;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.Infrastructure.Data;

public class ApplicationDbContextInitializer(
    ILogger<ApplicationDbContextInitializer> logger,
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole> roleManager)
{
    private const string PermissionClaimType = "permission";

    public async Task InitializeAsync()
    {
        try
        {
            await context.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while initializing the database.");
            throw;
        }
    }

    public async Task SeedAsync()
    {
        try
        {
            await TrySeedAsync();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while seeding the database.");
            throw;
        }
    }

    private async Task TrySeedAsync()
    {
        // Default roles
        await EnsureRoleExistsAsync(Roles.Administrator);
        await EnsureRoleExistsAsync(Roles.User);

        // Default users
        await SeedAdministratorAsync();
        await SeedDefaultUserAsync();
    }

    private async Task EnsureRoleExistsAsync(string roleName)
    {
        if (!await roleManager.RoleExistsAsync(roleName))
        {
            await roleManager.CreateAsync(new IdentityRole(roleName));
        }
    }

    private async Task SeedAdministratorAsync()
    {
        var administrator = new ApplicationUser
        {
            UserName = "admin@todoapp.com",
            Email = "admin@todoapp.com",
            FullName = "Administrator",
            EmailConfirmed = true
        };

        if (userManager.Users.All(u => u.UserName != administrator.UserName))
        {
            await userManager.CreateAsync(administrator, "Admin123!");
            await userManager.AddToRoleAsync(administrator, Roles.Administrator);
        }
    }

    private async Task SeedDefaultUserAsync()
    {
        var defaultUser = new ApplicationUser
        {
            UserName = "user@todoapp.com",
            Email = "user@todoapp.com",
            FullName = "Default User",
            EmailConfirmed = true
        };

        if (userManager.Users.All(u => u.UserName != defaultUser.UserName))
        {
            await userManager.CreateAsync(defaultUser, "User123!");
            await userManager.AddToRoleAsync(defaultUser, Roles.User);

            // Add default permissions for User role
            var permissions = Roles.GetDefaultPermissions(Roles.User);
            foreach (var permission in permissions)
            {
                await userManager.AddClaimAsync(defaultUser, new Claim(PermissionClaimType, permission));
            }
        }
    }
}
