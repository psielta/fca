using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Authorization;
using TodoApp.Application.Common.Authorization;
using TodoApp.Infrastructure.Identity.Authorization;

namespace TodoApp.Infrastructure.Tests.Identity.Authorization;

public class PermissionAuthorizationHandlerTests
{
    private readonly PermissionAuthorizationHandler _handler;

    public PermissionAuthorizationHandlerTests()
    {
        _handler = new PermissionAuthorizationHandler();
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsAdministrator_ShouldSucceed()
    {
        // Arrange
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, Roles.Administrator)
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        var requirement = new PermissionRequirement("TodoLists.Delete");
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            user,
            null);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAsync_WhenUserHasRequiredPermission_ShouldSucceed()
    {
        // Arrange
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, Roles.User),
            new Claim("permission", "TodoLists.View"),
            new Claim("permission", "TodoLists.Create")
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        var requirement = new PermissionRequirement("TodoLists.View");
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            user,
            null);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeTrue();
    }

    [Fact]
    public async Task HandleAsync_WhenUserDoesNotHaveRequiredPermission_ShouldNotSucceed()
    {
        // Arrange
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, Roles.User),
            new Claim("permission", "TodoLists.View")
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        var requirement = new PermissionRequirement("TodoLists.Delete");
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            user,
            null);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task HandleAsync_WhenUserHasNoPermissions_ShouldNotSucceed()
    {
        // Arrange
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, Roles.User)
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        var requirement = new PermissionRequirement("TodoLists.View");
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            user,
            null);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task HandleAsync_WhenUserIsNotAuthenticated_ShouldNotSucceed()
    {
        // Arrange
        var user = new ClaimsPrincipal(new ClaimsIdentity());
        var requirement = new PermissionRequirement("TodoLists.View");
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            user,
            null);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeFalse();
    }

    [Fact]
    public async Task HandleAsync_AdministratorBypassesAllPermissionChecks()
    {
        // Arrange
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, Roles.Administrator)
            // No permission claims at all
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));

        var permissions = new[]
        {
            Permissions.TodoLists.View,
            Permissions.TodoLists.Create,
            Permissions.TodoLists.Edit,
            Permissions.TodoLists.Delete,
            Permissions.TodoItems.View,
            Permissions.TodoItems.Create,
            Permissions.TodoItems.Edit,
            Permissions.TodoItems.Delete,
            Permissions.TodoItems.Complete
        };

        // Act & Assert
        foreach (var permission in permissions)
        {
            var requirement = new PermissionRequirement(permission);
            var context = new AuthorizationHandlerContext(
                new[] { requirement },
                user,
                null);

            await _handler.HandleAsync(context);

            context.HasSucceeded.Should().BeTrue($"Administrator should have access to {permission}");
        }
    }

    [Fact]
    public async Task HandleAsync_WithMultipleRolesIncludingAdministrator_ShouldSucceed()
    {
        // Arrange
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.Role, Roles.User),
            new Claim(ClaimTypes.Role, Roles.Administrator)
        };
        var user = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        var requirement = new PermissionRequirement("Any.Permission");
        var context = new AuthorizationHandlerContext(
            new[] { requirement },
            user,
            null);

        // Act
        await _handler.HandleAsync(context);

        // Assert
        context.HasSucceeded.Should().BeTrue();
    }
}
