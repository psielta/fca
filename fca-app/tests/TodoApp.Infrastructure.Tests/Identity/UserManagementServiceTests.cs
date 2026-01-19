using System.Security.Claims;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using NSubstitute;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Common.Exceptions;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.Infrastructure.Tests.Identity;

public class UserManagementServiceTests
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ICurrentUserService _currentUserService;
    private readonly UserManagementService _service;
    private readonly Guid _testTenantId = Guid.NewGuid();

    public UserManagementServiceTests()
    {
        var store = Substitute.For<IUserStore<ApplicationUser>>();
        _userManager = Substitute.For<UserManager<ApplicationUser>>(
            store, null, null, null, null, null, null, null, null);
        _currentUserService = Substitute.For<ICurrentUserService>();

        // Default tenant setup for multi-tenant tests
        _currentUserService.TenantId.Returns(_testTenantId);

        _service = new UserManagementService(_userManager, _currentUserService);
    }

    #region GetUserByIdAsync Tests

    [Fact]
    public async Task GetUserByIdAsync_WithValidId_ShouldReturnUserDto()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "test@example.com",
            FullName = "Test User",
            TenantId = _testTenantId
        };

        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.GetRolesAsync(user).Returns(new List<string> { Roles.User });
        _userManager.GetClaimsAsync(user).Returns(new List<Claim>());

        // Act
        var result = await _service.GetUserByIdAsync("user-123");

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be("user-123");
        result.Email.Should().Be("test@example.com");
        result.FullName.Should().Be("Test User");
        result.Roles.Should().Contain(Roles.User);
    }

    [Fact]
    public async Task GetUserByIdAsync_WithInvalidId_ShouldReturnNull()
    {
        // Arrange
        _userManager.FindByIdAsync("invalid-id").Returns((ApplicationUser?)null);

        // Act
        var result = await _service.GetUserByIdAsync("invalid-id");

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetUserByIdAsync_ForAdministrator_ShouldReturnAllPermissions()
    {
        // Arrange
        var user = new ApplicationUser
        {
            Id = "admin-123",
            Email = "admin@example.com",
            FullName = "Admin User",
            TenantId = _testTenantId
        };

        _userManager.FindByIdAsync("admin-123").Returns(user);
        _userManager.GetRolesAsync(user).Returns(new List<string> { Roles.Administrator });
        _userManager.GetClaimsAsync(user).Returns(new List<Claim>());

        // Act
        var result = await _service.GetUserByIdAsync("admin-123");

        // Assert
        result.Should().NotBeNull();
        result!.Permissions.Should().BeEquivalentTo(Permissions.All);
    }

    [Fact]
    public async Task GetUserByIdAsync_ForUserWithNoClaims_ShouldReturnEmptyPermissions()
    {
        // Arrange - User with no permission claims (explicit permissions only)
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "user@example.com",
            FullName = "Test User",
            TenantId = _testTenantId
        };

        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.GetRolesAsync(user).Returns(new List<string> { Roles.User });
        _userManager.GetClaimsAsync(user).Returns(new List<Claim>());

        // Act
        var result = await _service.GetUserByIdAsync("user-123");

        // Assert - With explicit permissions model, no claims = no permissions
        result.Should().NotBeNull();
        result!.Permissions.Should().BeEmpty();
    }

    [Fact]
    public async Task GetUserByIdAsync_ForUserWithExplicitClaims_ShouldReturnOnlyThoseClaims()
    {
        // Arrange - User with explicit permission claims
        var user = new ApplicationUser
        {
            Id = "user-123",
            Email = "user@example.com",
            FullName = "Test User",
            TenantId = _testTenantId
        };

        var claims = new List<Claim>
        {
            new("permission", Permissions.TodoLists.View),
            new("permission", Permissions.TodoLists.Create)
        };

        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.GetRolesAsync(user).Returns(new List<string> { Roles.User });
        _userManager.GetClaimsAsync(user).Returns(claims);

        // Act
        var result = await _service.GetUserByIdAsync("user-123");

        // Assert - Should return only explicit claims
        result.Should().NotBeNull();
        result!.Permissions.Should().HaveCount(2);
        result.Permissions.Should().Contain(Permissions.TodoLists.View);
        result.Permissions.Should().Contain(Permissions.TodoLists.Create);
    }

    #endregion

    #region CreateUserAsync Tests

    [Fact]
    public async Task CreateUserAsync_WithValidData_ShouldReturnUserId()
    {
        // Arrange
        _userManager.FindByEmailAsync("new@example.com").Returns((ApplicationUser?)null);
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), "Password123!")
            .Returns(IdentityResult.Success);
        _userManager.AddToRoleAsync(Arg.Any<ApplicationUser>(), Roles.User)
            .Returns(IdentityResult.Success);
        _userManager.AddClaimAsync(Arg.Any<ApplicationUser>(), Arg.Any<Claim>())
            .Returns(IdentityResult.Success);

        // Act
        var result = await _service.CreateUserAsync("new@example.com", "Password123!", "New User");

        // Assert
        result.Should().NotBeNullOrEmpty();
        await _userManager.Received(1).CreateAsync(Arg.Any<ApplicationUser>(), "Password123!");
        await _userManager.Received(1).AddToRoleAsync(Arg.Any<ApplicationUser>(), Roles.User);
    }

    [Fact]
    public async Task CreateUserAsync_ShouldAddDefaultPermissionsAsClaims()
    {
        // Arrange
        _userManager.FindByEmailAsync("new@example.com").Returns((ApplicationUser?)null);
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), "Password123!")
            .Returns(IdentityResult.Success);
        _userManager.AddToRoleAsync(Arg.Any<ApplicationUser>(), Roles.User)
            .Returns(IdentityResult.Success);
        _userManager.AddClaimAsync(Arg.Any<ApplicationUser>(), Arg.Any<Claim>())
            .Returns(IdentityResult.Success);

        var defaultPermissions = Roles.GetDefaultPermissions(Roles.User);

        // Act
        await _service.CreateUserAsync("new@example.com", "Password123!", "New User");

        // Assert - Should add one claim for each default permission
        await _userManager.Received(defaultPermissions.Count)
            .AddClaimAsync(Arg.Any<ApplicationUser>(), Arg.Any<Claim>());

        // Verify each default permission was added as a claim
        foreach (var permission in defaultPermissions)
        {
            await _userManager.Received(1).AddClaimAsync(
                Arg.Any<ApplicationUser>(),
                Arg.Is<Claim>(c => c.Type == "permission" && c.Value == permission));
        }
    }

    [Fact]
    public async Task CreateUserAsync_WithExistingEmail_ShouldThrowValidationException()
    {
        // Arrange
        var existingUser = new ApplicationUser { Email = "existing@example.com" };
        _userManager.FindByEmailAsync("existing@example.com").Returns(existingUser);

        // Act
        var act = () => _service.CreateUserAsync("existing@example.com", "Password123!", "User");

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Email"));
    }

    [Fact]
    public async Task CreateUserAsync_WithInvalidPassword_ShouldThrowValidationException()
    {
        // Arrange
        _userManager.FindByEmailAsync("new@example.com").Returns((ApplicationUser?)null);
        _userManager.CreateAsync(Arg.Any<ApplicationUser>(), "weak")
            .Returns(IdentityResult.Failed(new IdentityError
            {
                Code = "PasswordTooShort",
                Description = "Password must be at least 8 characters"
            }));

        // Act
        var act = () => _service.CreateUserAsync("new@example.com", "weak", "User");

        // Assert
        await act.Should().ThrowAsync<ValidationException>();
    }

    #endregion

    #region UpdateUserAsync Tests

    [Fact]
    public async Task UpdateUserAsync_WithValidData_ShouldUpdateUser()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", FullName = "Old Name", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.UpdateAsync(user).Returns(IdentityResult.Success);

        // Act
        await _service.UpdateUserAsync("user-123", "New Name");

        // Assert
        user.FullName.Should().Be("New Name");
        await _userManager.Received(1).UpdateAsync(user);
    }

    [Fact]
    public async Task UpdateUserAsync_WithInvalidId_ShouldThrowNotFoundException()
    {
        // Arrange
        _userManager.FindByIdAsync("invalid-id").Returns((ApplicationUser?)null);

        // Act
        var act = () => _service.UpdateUserAsync("invalid-id", "New Name");

        // Assert
        await act.Should().ThrowAsync<NotFoundException>();
    }

    #endregion

    #region DeleteUserAsync Tests

    [Fact]
    public async Task DeleteUserAsync_WithValidId_ShouldDeleteUser()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.IsInRoleAsync(user, Roles.Administrator).Returns(false);
        _userManager.DeleteAsync(user).Returns(IdentityResult.Success);
        _currentUserService.UserId.Returns("other-user");

        // Act
        await _service.DeleteUserAsync("user-123");

        // Assert
        await _userManager.Received(1).DeleteAsync(user);
    }

    [Fact]
    public async Task DeleteUserAsync_WhenDeletingSelf_ShouldThrowValidationException()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _currentUserService.UserId.Returns("user-123");

        // Act
        var act = () => _service.DeleteUserAsync("user-123");

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Id"));
    }

    [Fact]
    public async Task DeleteUserAsync_WhenDeletingLastAdmin_ShouldThrowValidationException()
    {
        // Arrange
        var adminUser = new ApplicationUser { Id = "admin-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("admin-123").Returns(adminUser);
        _userManager.IsInRoleAsync(adminUser, Roles.Administrator).Returns(true);
        _userManager.GetUsersInRoleAsync(Roles.Administrator)
            .Returns(new List<ApplicationUser> { adminUser });
        _currentUserService.UserId.Returns("other-user");

        // Act
        var act = () => _service.DeleteUserAsync("admin-123");

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Id"));
    }

    #endregion

    #region Role Management Tests

    [Fact]
    public async Task AddRoleToUserAsync_WithValidRole_ShouldAddRole()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.IsInRoleAsync(user, Roles.Administrator).Returns(false);
        _userManager.AddToRoleAsync(user, Roles.Administrator).Returns(IdentityResult.Success);

        // Act
        await _service.AddRoleToUserAsync("user-123", Roles.Administrator);

        // Assert
        await _userManager.Received(1).AddToRoleAsync(user, Roles.Administrator);
    }

    [Fact]
    public async Task AddRoleToUserAsync_WithInvalidRole_ShouldThrowValidationException()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);

        // Act
        var act = () => _service.AddRoleToUserAsync("user-123", "InvalidRole");

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("RoleName"));
    }

    [Fact]
    public async Task AddRoleToUserAsync_WhenUserAlreadyHasRole_ShouldThrowValidationException()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.IsInRoleAsync(user, Roles.User).Returns(true);

        // Act
        var act = () => _service.AddRoleToUserAsync("user-123", Roles.User);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("RoleName"));
    }

    [Fact]
    public async Task RemoveRoleFromUserAsync_WithValidRole_ShouldRemoveRole()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.IsInRoleAsync(user, Roles.User).Returns(true);
        _userManager.RemoveFromRoleAsync(user, Roles.User).Returns(IdentityResult.Success);

        // Act
        await _service.RemoveRoleFromUserAsync("user-123", Roles.User);

        // Assert
        await _userManager.Received(1).RemoveFromRoleAsync(user, Roles.User);
    }

    [Fact]
    public async Task RemoveRoleFromUserAsync_WhenRemovingLastAdminRole_ShouldThrowValidationException()
    {
        // Arrange
        var adminUser = new ApplicationUser { Id = "admin-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("admin-123").Returns(adminUser);
        _userManager.IsInRoleAsync(adminUser, Roles.Administrator).Returns(true);
        _userManager.GetUsersInRoleAsync(Roles.Administrator)
            .Returns(new List<ApplicationUser> { adminUser });

        // Act
        var act = () => _service.RemoveRoleFromUserAsync("admin-123", Roles.Administrator);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("RoleName"));
    }

    #endregion

    #region Permission Management Tests

    [Fact]
    public async Task AddPermissionToUserAsync_WithValidPermission_ShouldAddPermission()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.GetClaimsAsync(user).Returns(new List<Claim>());
        _userManager.AddClaimAsync(user, Arg.Any<Claim>()).Returns(IdentityResult.Success);

        // Act
        await _service.AddPermissionToUserAsync("user-123", Permissions.TodoLists.View);

        // Assert
        await _userManager.Received(1).AddClaimAsync(user,
            Arg.Is<Claim>(c => c.Type == "permission" && c.Value == Permissions.TodoLists.View));
    }

    [Fact]
    public async Task AddPermissionToUserAsync_WithInvalidPermission_ShouldThrowValidationException()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);

        // Act
        var act = () => _service.AddPermissionToUserAsync("user-123", "Invalid.Permission");

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Permission"));
    }

    [Fact]
    public async Task RemovePermissionFromUserAsync_WithValidPermission_ShouldRemovePermission()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        var claim = new Claim("permission", Permissions.TodoLists.View);
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.GetClaimsAsync(user).Returns(new List<Claim> { claim });
        _userManager.RemoveClaimAsync(user, claim).Returns(IdentityResult.Success);

        // Act
        await _service.RemovePermissionFromUserAsync("user-123", Permissions.TodoLists.View);

        // Assert
        await _userManager.Received(1).RemoveClaimAsync(user, claim);
    }

    [Fact]
    public async Task RemovePermissionFromUserAsync_WhenUserDoesNotHavePermission_ShouldThrowValidationException()
    {
        // Arrange
        var user = new ApplicationUser { Id = "user-123", TenantId = _testTenantId };
        _userManager.FindByIdAsync("user-123").Returns(user);
        _userManager.GetClaimsAsync(user).Returns(new List<Claim>());

        // Act
        var act = () => _service.RemovePermissionFromUserAsync("user-123", Permissions.TodoLists.View);

        // Assert
        await act.Should().ThrowAsync<ValidationException>()
            .Where(e => e.Errors.ContainsKey("Permission"));
    }

    #endregion
}
