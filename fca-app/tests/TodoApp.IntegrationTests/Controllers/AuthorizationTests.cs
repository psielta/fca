using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.IntegrationTests.Fixtures;

namespace TodoApp.IntegrationTests.Controllers;

public class AuthorizationTests : IntegrationTestBase
{
    public AuthorizationTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    #region Admin Access Tests

    [Fact]
    public async Task Admin_CanAccessTodoLists_GetAll()
    {
        // Arrange - Create a fresh admin (first user in new tenant)
        var admin = await RegisterUserInNewTenantAsync();
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);

        // Act
        var response = await client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_CanCreateTodoList()
    {
        // Arrange - Create a fresh admin (first user in new tenant)
        var admin = await RegisterUserInNewTenantAsync();
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);
        var command = new CreateTodoListCommand("Admin List", "Created by admin");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task Admin_CanDeleteTodoList()
    {
        // Arrange - Create a fresh admin (first user in new tenant)
        var admin = await RegisterUserInNewTenantAsync();
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", admin.Token);

        // Create a list first
        var createCommand = new CreateTodoListCommand("List to delete", "Will be deleted");
        var createResponse = await client.PostAsJsonAsync("/api/v1/todolists", createCommand);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTodoListResponse>();

        // Act
        var response = await client.DeleteAsync($"/api/v1/todolists/{created!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    #endregion

    #region User Access Tests

    [Fact]
    public async Task AuthenticatedUser_CanAccessTodoLists_GetAll()
    {
        // Arrange - Create tenant with admin, then regular user
        var admin = await RegisterUserInNewTenantAsync();
        var user = await RegisterUserInExistingTenantAsync(admin.Tenant.Slug);
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);

        // Act
        var response = await client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task AuthenticatedUser_CanCreateTodoList()
    {
        // Arrange - Create tenant with admin, then regular user
        var admin = await RegisterUserInNewTenantAsync();
        var user = await RegisterUserInExistingTenantAsync(admin.Tenant.Slug);
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);
        var command = new CreateTodoListCommand("User List", "Created by user");

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Fact]
    public async Task AuthenticatedUser_CanAccessTodoItems()
    {
        // Arrange - Create tenant with admin, then regular user
        var admin = await RegisterUserInNewTenantAsync();
        var user = await RegisterUserInExistingTenantAsync(admin.Tenant.Slug);
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);

        // Create a list first
        var createCommand = new CreateTodoListCommand("Test List", "Test");
        var createResponse = await client.PostAsJsonAsync("/api/v1/todolists", createCommand);
        var created = await createResponse.Content.ReadFromJsonAsync<CreateTodoListResponse>();

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems?todoListId={created!.Id}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region Unauthenticated Access Tests

    [Fact]
    public async Task Unauthenticated_CannotAccessTodoLists()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Unauthenticated_CannotCreateTodoList()
    {
        // Arrange
        var command = new CreateTodoListCommand("Test List", "Test");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Unauthenticated_CannotAccessTodoItems()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/todoitems?todoListId=" + Guid.NewGuid());

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region Seeded Users Tests

    [Fact]
    public async Task SeededAdmin_CanLogin()
    {
        // Act
        var authResponse = await LoginAsAdminAsync();

        // Assert
        authResponse.Should().NotBeNull();
        authResponse.Token.Should().NotBeNullOrEmpty();
        authResponse.Email.Should().Be(AdminEmail);
        authResponse.Tenant.Should().NotBeNull();
    }

    [Fact]
    public async Task SeededDefaultUser_CanLogin()
    {
        // Act
        var authResponse = await LoginAsDefaultUserAsync();

        // Assert
        authResponse.Should().NotBeNull();
        authResponse.Token.Should().NotBeNullOrEmpty();
        authResponse.Email.Should().Be(DefaultUserEmail);
        authResponse.Tenant.Should().NotBeNull();
    }

    [Fact]
    public async Task SeededDefaultUser_HasAllPermissions()
    {
        // Arrange
        var client = await CreateDefaultUserClientAsync();

        // Act - Try to perform all operations
        var getListsResponse = await client.GetAsync("/api/v1/todolists");
        var createListCommand = new CreateTodoListCommand("Default User List", "Test");
        var createListResponse = await client.PostAsJsonAsync("/api/v1/todolists", createListCommand);
        var created = await createListResponse.Content.ReadFromJsonAsync<CreateTodoListResponse>();
        var getItemsResponse = await client.GetAsync($"/api/v1/todoitems?todoListId={created!.Id}");

        // Assert
        getListsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createListResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        getItemsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    #endregion

    #region New User Permission Tests

    [Fact]
    public async Task NewlyRegisteredUser_InExistingTenant_HasDefaultPermissions()
    {
        // Arrange - Create tenant with admin, then regular user
        var admin = await RegisterUserInNewTenantAsync();
        var user = await RegisterUserInExistingTenantAsync(admin.Tenant.Slug);
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", user.Token);

        // Act - Verify user has default permissions by trying various operations
        var getListsResponse = await client.GetAsync("/api/v1/todolists");
        var createListCommand = new CreateTodoListCommand("New User List", "Test");
        var createListResponse = await client.PostAsJsonAsync("/api/v1/todolists", createListCommand);
        var created = await createListResponse.Content.ReadFromJsonAsync<CreateTodoListResponse>();
        var deleteResponse = await client.DeleteAsync($"/api/v1/todolists/{created!.Id}");

        // Assert - All operations should succeed for user with default permissions
        getListsResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        createListResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        deleteResponse.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task FirstUserInTenant_BecomesAdministrator()
    {
        // Arrange
        var admin = await RegisterUserInNewTenantAsync();

        // Assert
        admin.Roles.Should().Contain("Administrator");
        admin.Tenant.Should().NotBeNull();
        admin.Tenant.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task SecondUserInTenant_BecomesUser()
    {
        // Arrange
        var admin = await RegisterUserInNewTenantAsync();
        var user = await RegisterUserInExistingTenantAsync(admin.Tenant.Slug);

        // Assert
        user.Roles.Should().Contain("User");
        user.Roles.Should().NotContain("Administrator");
        user.Tenant.Id.Should().Be(admin.Tenant.Id);
    }

    #endregion
}
