using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using TodoApp.Infrastructure.Services;

namespace TodoApp.Infrastructure.Tests.Services;

public class CurrentUserServiceTests
{
    [Fact]
    public void UserId_WhenUserIsAuthenticated_ShouldReturnUserId()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var httpContextAccessor = CreateHttpContextAccessor(userId);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.UserId;

        // Assert
        result.Should().Be(userId);
    }

    [Fact]
    public void UserId_WhenNoHttpContext_ShouldReturnNull()
    {
        // Arrange
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        httpContextAccessor.HttpContext.Returns((HttpContext?)null);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.UserId;

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void UserId_WhenNoUser_ShouldReturnNull()
    {
        // Arrange
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        httpContextAccessor.HttpContext.Returns(httpContext);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.UserId;

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void UserId_WhenNoNameIdentifierClaim_ShouldReturnNull()
    {
        // Arrange
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        var claims = new[] { new Claim(ClaimTypes.Email, "test@example.com") };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims));
        httpContextAccessor.HttpContext.Returns(httpContext);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.UserId;

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public void IsAuthenticated_WhenUserIdIsNotNull_ShouldReturnTrue()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var httpContextAccessor = CreateHttpContextAccessor(userId);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.IsAuthenticated;

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsAuthenticated_WhenUserIdIsNull_ShouldReturnFalse()
    {
        // Arrange
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        httpContextAccessor.HttpContext.Returns((HttpContext?)null);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.IsAuthenticated;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsAuthenticated_WhenNoNameIdentifierClaim_ShouldReturnFalse()
    {
        // Arrange
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        var claims = new[] { new Claim(ClaimTypes.Email, "test@example.com") };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims));
        httpContextAccessor.HttpContext.Returns(httpContext);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.IsAuthenticated;

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void Permissions_WhenUserHasPermissions_ShouldReturnPermissions()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var permissions = new[] { "TodoLists.View", "TodoLists.Create" };
        var httpContextAccessor = CreateHttpContextAccessorWithPermissions(userId, permissions: permissions);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.Permissions;

        // Assert
        result.Should().BeEquivalentTo(permissions);
    }

    [Fact]
    public void Permissions_WhenNoPermissions_ShouldReturnEmptyList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var httpContextAccessor = CreateHttpContextAccessor(userId);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.Permissions;

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Permissions_WhenNoHttpContext_ShouldReturnEmptyList()
    {
        // Arrange
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        httpContextAccessor.HttpContext.Returns((HttpContext?)null);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.Permissions;

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void Roles_WhenUserHasRoles_ShouldReturnRoles()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var roles = new[] { "Administrator", "User" };
        var httpContextAccessor = CreateHttpContextAccessorWithPermissions(userId, roles: roles);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.Roles;

        // Assert
        result.Should().BeEquivalentTo(roles);
    }

    [Fact]
    public void Roles_WhenNoRoles_ShouldReturnEmptyList()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var httpContextAccessor = CreateHttpContextAccessor(userId);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.Roles;

        // Assert
        result.Should().BeEmpty();
    }

    [Fact]
    public void HasPermission_WhenUserHasPermission_ShouldReturnTrue()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var permissions = new[] { "TodoLists.View", "TodoLists.Create" };
        var httpContextAccessor = CreateHttpContextAccessorWithPermissions(userId, permissions: permissions);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.HasPermission("TodoLists.View");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void HasPermission_WhenUserDoesNotHavePermission_ShouldReturnFalse()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var permissions = new[] { "TodoLists.View", "TodoLists.Create" };
        var httpContextAccessor = CreateHttpContextAccessorWithPermissions(userId, permissions: permissions);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.HasPermission("TodoLists.Delete");

        // Assert
        result.Should().BeFalse();
    }

    [Fact]
    public void IsInRole_WhenUserIsInRole_ShouldReturnTrue()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var roles = new[] { "Administrator", "User" };
        var httpContextAccessor = CreateHttpContextAccessorWithPermissions(userId, roles: roles);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.IsInRole("Administrator");

        // Assert
        result.Should().BeTrue();
    }

    [Fact]
    public void IsInRole_WhenUserIsNotInRole_ShouldReturnFalse()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var roles = new[] { "User" };
        var httpContextAccessor = CreateHttpContextAccessorWithPermissions(userId, roles: roles);
        var service = new CurrentUserService(httpContextAccessor);

        // Act
        var result = service.IsInRole("Administrator");

        // Assert
        result.Should().BeFalse();
    }

    private static IHttpContextAccessor CreateHttpContextAccessor(string userId)
    {
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Email, "test@example.com")
        };
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        httpContextAccessor.HttpContext.Returns(httpContext);
        return httpContextAccessor;
    }

    private static IHttpContextAccessor CreateHttpContextAccessorWithPermissions(
        string userId,
        string[]? roles = null,
        string[]? permissions = null)
    {
        var httpContextAccessor = Substitute.For<IHttpContextAccessor>();
        var httpContext = new DefaultHttpContext();
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Email, "test@example.com")
        };

        if (roles != null)
        {
            claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));
        }

        if (permissions != null)
        {
            claims.AddRange(permissions.Select(permission => new Claim("permission", permission)));
        }

        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "TestAuth"));
        httpContextAccessor.HttpContext.Returns(httpContext);
        return httpContextAccessor;
    }
}
