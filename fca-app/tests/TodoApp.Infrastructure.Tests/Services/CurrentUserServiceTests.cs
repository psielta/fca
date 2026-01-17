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
}
