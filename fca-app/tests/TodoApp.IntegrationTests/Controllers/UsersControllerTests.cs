using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using TodoApp.Application.Common.Authorization;
using TodoApp.Application.Features.Users.Commands.CreateUser;
using TodoApp.Application.Features.Users.Commands.UpdateUser;
using TodoApp.Application.Features.Users.Models;
using TodoApp.IntegrationTests.Fixtures;
using TodoApp.WebApi.Controllers;

namespace TodoApp.IntegrationTests.Controllers;

public class UsersControllerTests : IntegrationTestBase
{
    public UsersControllerTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    #region GET /api/v1/users Tests

    [Fact]
    public async Task GetAll_AsAdmin_ShouldReturnUserList()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Act
        var response = await client.GetAsync("/api/v1/users");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        result.Should().NotBeNull();
        result!.Should().HaveCountGreaterThanOrEqualTo(2); // At least admin and default user
    }

    [Fact]
    public async Task GetAll_AsRegularUser_ShouldReturn200()
    {
        // Arrange - Regular users (User role) have Users.View permission by default
        var client = await CreateRegularUserClientAsync();

        // Act
        var response = await client.GetAsync("/api/v1/users");

        // Assert - User role includes Users.View permission
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task GetAll_WithoutAuth_ShouldReturn401()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/users");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region GET /api/v1/users/{id} Tests

    [Fact]
    public async Task GetById_AsAdmin_WithValidId_ShouldReturnUser()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // First get all users to get a valid ID
        var usersResponse = await client.GetAsync("/api/v1/users");
        var users = await usersResponse.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        var userId = users!.First().Id;

        // Act
        var response = await client.GetAsync($"/api/v1/users/{userId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<UserDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(userId);
    }

    [Fact]
    public async Task GetById_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Act
        var response = await client.GetAsync("/api/v1/users/invalid-id-12345");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region POST /api/v1/users Tests

    [Fact]
    public async Task Create_AsAdmin_WithValidData_ShouldReturn201()
    {
        // Arrange
        var client = await CreateAdminClientAsync();
        var email = $"newuser_{Guid.NewGuid():N}@example.com";
        var command = new CreateUserCommand(email, "Password123!", "New User");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/users", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var result = await response.Content.ReadFromJsonAsync<CreateUserResponse>();
        result.Should().NotBeNull();
        result!.Email.Should().Be(email);
        result.FullName.Should().Be("New User");
    }

    [Fact]
    public async Task Create_AsRegularUser_ShouldReturn403()
    {
        // Arrange - Regular users don't have Users.Create permission
        var client = await CreateRegularUserClientAsync();
        var command = new CreateUserCommand("forbidden@example.com", "Password123!", "User");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/users", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Create_WithExistingEmail_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAdminClientAsync();
        var command = new CreateUserCommand(AdminEmail, "Password123!", "Duplicate User");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/users", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithWeakPassword_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAdminClientAsync();
        var command = new CreateUserCommand("weak@example.com", "123", "User");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/users", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region PUT /api/v1/users/{id} Tests

    [Fact]
    public async Task Update_AsAdmin_WithValidData_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Create a user first
        var email = $"toupdate_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Original Name"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        var command = new UpdateUserCommand(createdUser!.Id, "Updated Name");

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/users/{createdUser.Id}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify update
        var getResponse = await client.GetAsync($"/api/v1/users/{createdUser.Id}");
        var result = await getResponse.Content.ReadFromJsonAsync<UserDto>();
        result!.FullName.Should().Be("Updated Name");
    }

    [Fact]
    public async Task Update_AsRegularUser_ShouldReturn403()
    {
        // Arrange
        var client = await CreateRegularUserClientAsync();
        var command = new UpdateUserCommand("some-id", "New Name");

        // Act
        var response = await client.PutAsJsonAsync("/api/v1/users/some-id", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Update_WithMismatchedId_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAdminClientAsync();
        var command = new UpdateUserCommand("id-1", "Name");

        // Act
        var response = await client.PutAsJsonAsync("/api/v1/users/id-2", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region DELETE /api/v1/users/{id} Tests

    [Fact]
    public async Task Delete_AsAdmin_WithValidId_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Create a user to delete
        var email = $"todelete_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "To Delete"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        // Act
        var response = await client.DeleteAsync($"/api/v1/users/{createdUser!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify deletion
        var getResponse = await client.GetAsync($"/api/v1/users/{createdUser.Id}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_AsRegularUser_ShouldReturn403()
    {
        // Arrange
        var client = await CreateRegularUserClientAsync();

        // Act
        var response = await client.DeleteAsync("/api/v1/users/some-id");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    #endregion

    #region Available Roles and Permissions Tests

    [Fact]
    public async Task GetAvailableRoles_WithValidToken_ShouldReturnAllRoles()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Act
        var response = await client.GetAsync("/api/v1/users/roles");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<List<string>>();
        result.Should().NotBeNull();
        result.Should().Contain("Administrator");
        result.Should().Contain("User");
        result.Should().BeEquivalentTo(Roles.All);
    }

    [Fact]
    public async Task GetAvailableRoles_WithoutToken_ShouldReturn401()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/users/roles");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAvailablePermissions_WithValidToken_ShouldReturnAllPermissions()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Act
        var response = await client.GetAsync("/api/v1/users/permissions");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<List<PermissionDefinition>>();
        result.Should().NotBeNull();
        result.Should().HaveCount(Permissions.AllDefinitions.Count);
        result.Should().Contain(p => p.Key == "TodoLists.View");
        result.Should().Contain(p => p.Key == "Users.ManageRoles");
        result.Should().AllSatisfy(p =>
        {
            p.Key.Should().NotBeNullOrEmpty();
            p.Module.Should().NotBeNullOrEmpty();
            p.Action.Should().NotBeNullOrEmpty();
            p.Description.Should().NotBeNullOrEmpty();
        });
    }

    [Fact]
    public async Task GetAvailablePermissions_WithoutToken_ShouldReturn401()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/users/permissions");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region Roles Management Tests

    [Fact]
    public async Task GetRoles_AsAdmin_ShouldReturnRolesList()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        var usersResponse = await client.GetAsync("/api/v1/users");
        var users = await usersResponse.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        var userId = users!.First().Id;

        // Act
        var response = await client.GetAsync($"/api/v1/users/{userId}/roles");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<List<string>>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AddRole_AsAdmin_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Create a user first
        var email = $"roletest_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Role Test User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        var request = new AddRoleRequest("Administrator");

        // Act
        var response = await client.PostAsJsonAsync($"/api/v1/users/{createdUser!.Id}/roles", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task AddRole_AsRegularUser_ShouldReturn403()
    {
        // Arrange
        var client = await CreateRegularUserClientAsync();
        var request = new AddRoleRequest("Administrator");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/users/some-id/roles", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AddRole_WithInvalidRole_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        var usersResponse = await client.GetAsync("/api/v1/users");
        var users = await usersResponse.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        var userId = users!.First().Id;

        var request = new AddRoleRequest("InvalidRole");

        // Act
        var response = await client.PostAsJsonAsync($"/api/v1/users/{userId}/roles", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RemoveRole_AsAdmin_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Create a user and add a role
        var email = $"removerole_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Remove Role User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        // The user has the User role by default, so we can remove it
        // Act
        var response = await client.DeleteAsync($"/api/v1/users/{createdUser!.Id}/roles/User");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    #endregion

    #region Permissions Management Tests

    [Fact]
    public async Task GetPermissions_AsAdmin_ShouldReturnPermissionsList()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        var usersResponse = await client.GetAsync("/api/v1/users");
        var users = await usersResponse.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        var userId = users!.First().Id;

        // Act
        var response = await client.GetAsync($"/api/v1/users/{userId}/permissions");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<List<string>>();
        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AddPermission_AsAdmin_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Create a user first
        var email = $"permtest_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Permission Test User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        var request = new AddPermissionRequest("Users.Create");

        // Act
        var response = await client.PostAsJsonAsync($"/api/v1/users/{createdUser!.Id}/permissions", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task AddPermission_AsRegularUser_ShouldReturn403()
    {
        // Arrange
        var client = await CreateRegularUserClientAsync();
        var request = new AddPermissionRequest("Users.Create");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/users/some-id/permissions", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task AddPermission_WithInvalidPermission_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        var usersResponse = await client.GetAsync("/api/v1/users");
        var users = await usersResponse.Content.ReadFromJsonAsync<List<UserSummaryDto>>();
        var userId = users!.First().Id;

        var request = new AddPermissionRequest("Invalid.Permission");

        // Act
        var response = await client.PostAsJsonAsync($"/api/v1/users/{userId}/permissions", request);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task RemovePermission_AsAdmin_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAdminClientAsync();

        // Create a user and add a permission first
        var email = $"removeperm_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Remove Permission User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        // Add a permission
        await client.PostAsJsonAsync($"/api/v1/users/{createdUser!.Id}/permissions",
            new AddPermissionRequest("Users.Create"));

        // Act
        var response = await client.DeleteAsync($"/api/v1/users/{createdUser.Id}/permissions/Users.Create");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task RemovePermission_DefaultPermission_ShouldReturn204()
    {
        // Arrange - With explicit permissions model, default permissions are saved as claims
        // and can be removed without adding them first
        var client = await CreateAdminClientAsync();

        var email = $"removedefault_{Guid.NewGuid():N}@example.com";
        var createResponse = await client.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Remove Default Permission User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        // Act - Remove a default permission (Users.View is a default permission for User role)
        var response = await client.DeleteAsync($"/api/v1/users/{createdUser!.Id}/permissions/Users.View");

        // Assert - Should succeed because default permissions are saved as explicit claims
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task GetAll_AsUserWithRemovedViewPermission_ShouldReturn403()
    {
        // Arrange - Remove Users.View permission from a regular user
        var adminClient = await CreateAdminClientAsync();
        var email = $"noperm_{Guid.NewGuid():N}@example.com";
        var password = "Test@123456";

        var createResponse = await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, password, "No Permission User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        // Remove the Users.View permission (which is saved as an explicit claim by default)
        await adminClient.DeleteAsync($"/api/v1/users/{createdUser!.Id}/permissions/Users.View");

        // Login as the user to get a new token without the permission
        var authResponse = await LoginUserAsync(email, password);
        var userClient = Factory.CreateClient();
        userClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse.Token);

        // Act
        var response = await userClient.GetAsync("/api/v1/users");

        // Assert - Should be forbidden because Users.View was removed
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task CreateUser_ShouldSaveDefaultPermissionsAsClaims()
    {
        // Arrange
        var adminClient = await CreateAdminClientAsync();
        var email = $"defaultperms_{Guid.NewGuid():N}@example.com";

        // Act - Create a user
        var createResponse = await adminClient.PostAsJsonAsync("/api/v1/users",
            new CreateUserCommand(email, "Password123!", "Default Permissions User"));
        var createdUser = await createResponse.Content.ReadFromJsonAsync<CreateUserResponse>();

        // Get the user's permissions
        var permissionsResponse = await adminClient.GetAsync($"/api/v1/users/{createdUser!.Id}/permissions");
        var permissions = await permissionsResponse.Content.ReadFromJsonAsync<List<string>>();

        // Assert - Should have all default permissions for User role
        permissions.Should().NotBeNull();
        permissions.Should().Contain(Permissions.TodoLists.View);
        permissions.Should().Contain(Permissions.TodoLists.Create);
        permissions.Should().Contain(Permissions.TodoLists.Edit);
        permissions.Should().Contain(Permissions.TodoLists.Delete);
        permissions.Should().Contain(Permissions.TodoItems.View);
        permissions.Should().Contain(Permissions.TodoItems.Create);
        permissions.Should().Contain(Permissions.TodoItems.Edit);
        permissions.Should().Contain(Permissions.TodoItems.Delete);
        permissions.Should().Contain(Permissions.TodoItems.Complete);
        permissions.Should().Contain(Permissions.Users.View);
    }

    #endregion
}
