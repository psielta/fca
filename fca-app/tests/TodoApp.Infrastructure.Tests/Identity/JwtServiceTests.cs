using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.Infrastructure.Tests.Identity;

public class JwtServiceTests
{
    private readonly JwtService _service;
    private readonly IConfiguration _configuration;
    private readonly Guid _testTenantId = Guid.NewGuid();

    public JwtServiceTests()
    {
        var configValues = new Dictionary<string, string?>
        {
            { "JwtSettings:Secret", "ThisIsAVeryLongSecretKeyForTestingPurposesOnly123456!" },
            { "JwtSettings:Issuer", "TestIssuer" },
            { "JwtSettings:Audience", "TestAudience" },
            { "JwtSettings:ExpirationMinutes", "60" }
        };

        _configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(configValues)
            .Build();

        _service = new JwtService(_configuration);
    }

    [Fact]
    public void GenerateToken_ShouldReturnValidJwtToken()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string> { "TodoLists.View" };

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        token.Should().NotBeNullOrEmpty();
        var handler = new JwtSecurityTokenHandler();
        handler.CanReadToken(token).Should().BeTrue();
    }

    [Fact]
    public void GenerateToken_ShouldContainCorrectClaims()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User", "Admin" };
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        jwtToken.Claims.Should().Contain(c => c.Type == ClaimTypes.NameIdentifier && c.Value == userId);
        jwtToken.Claims.Should().Contain(c => c.Type == ClaimTypes.Email && c.Value == email);
        jwtToken.Claims.Should().Contain(c => c.Type == ClaimTypes.Name && c.Value == fullName);
        jwtToken.Claims.Should().Contain(c => c.Type == "tenant_id" && c.Value == _testTenantId.ToString());
        jwtToken.Claims.Should().Contain(c => c.Type == JwtRegisteredClaimNames.Jti);
    }

    [Fact]
    public void GenerateToken_ShouldContainRoleClaims()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User", "Admin", "Manager" };
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var roleClaims = jwtToken.Claims.Where(c => c.Type == ClaimTypes.Role).ToList();
        roleClaims.Should().HaveCount(3);
        roleClaims.Select(c => c.Value).Should().Contain("User");
        roleClaims.Select(c => c.Value).Should().Contain("Admin");
        roleClaims.Select(c => c.Value).Should().Contain("Manager");
    }

    [Fact]
    public void GenerateToken_WithEmptyRoles_ShouldNotContainRoleClaims()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string>();
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var roleClaims = jwtToken.Claims.Where(c => c.Type == ClaimTypes.Role).ToList();
        roleClaims.Should().BeEmpty();
    }

    [Fact]
    public void GenerateToken_ShouldHaveCorrectIssuer()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        jwtToken.Issuer.Should().Be("TestIssuer");
    }

    [Fact]
    public void GenerateToken_ShouldHaveCorrectAudience()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        jwtToken.Audiences.Should().Contain("TestAudience");
    }

    [Fact]
    public void GenerateToken_ShouldHaveCorrectExpiration()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string>();
        var beforeGeneration = DateTime.UtcNow;

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var expectedExpiration = beforeGeneration.AddMinutes(60);
        jwtToken.ValidTo.Should().BeCloseTo(expectedExpiration, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public void GenerateToken_EachTokenShouldHaveUniqueJti()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string>();

        // Act
        var token1 = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);
        var token2 = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken1 = handler.ReadJwtToken(token1);
        var jwtToken2 = handler.ReadJwtToken(token2);

        var jti1 = jwtToken1.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value;
        var jti2 = jwtToken2.Claims.First(c => c.Type == JwtRegisteredClaimNames.Jti).Value;

        jti1.Should().NotBe(jti2);
    }

    [Fact]
    public void GenerateToken_ShouldContainPermissionClaims()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string> { "TodoLists.View", "TodoLists.Create", "TodoItems.View" };

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var permissionClaims = jwtToken.Claims.Where(c => c.Type == "permission").ToList();
        permissionClaims.Should().HaveCount(3);
        permissionClaims.Select(c => c.Value).Should().Contain("TodoLists.View");
        permissionClaims.Select(c => c.Value).Should().Contain("TodoLists.Create");
        permissionClaims.Select(c => c.Value).Should().Contain("TodoItems.View");
    }

    [Fact]
    public void GenerateToken_WithEmptyPermissions_ShouldNotContainPermissionClaims()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var roles = new List<string> { "User" };
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, _testTenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var permissionClaims = jwtToken.Claims.Where(c => c.Type == "permission").ToList();
        permissionClaims.Should().BeEmpty();
    }

    [Fact]
    public void GenerateToken_ShouldContainTenantIdClaim()
    {
        // Arrange
        var userId = Guid.NewGuid().ToString();
        var email = "test@example.com";
        var fullName = "Test User";
        var tenantId = Guid.NewGuid();
        var roles = new List<string> { "User" };
        var permissions = new List<string>();

        // Act
        var token = _service.GenerateToken(userId, email, fullName, tenantId, roles, permissions);

        // Assert
        var handler = new JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        var tenantIdClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "tenant_id");
        tenantIdClaim.Should().NotBeNull();
        tenantIdClaim!.Value.Should().Be(tenantId.ToString());
    }

    [Fact]
    public void GetExpirationTime_ShouldReturnFutureTime()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var result = _service.GetExpirationTime();

        // Assert
        result.Should().BeAfter(before);
        result.Should().BeCloseTo(before.AddMinutes(60), TimeSpan.FromSeconds(5));
    }
}
