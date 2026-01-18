using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.IntegrationTests.Fixtures;

namespace TodoApp.IntegrationTests.Controllers;

public class AuthControllerTests : IntegrationTestBase
{
    public AuthControllerTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    #region Register Tests

    [Fact]
    public async Task Register_WithValidData_ShouldReturnToken()
    {
        // Arrange
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            "Test@123456",
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(command.Email);
        result.FullName.Should().Be(command.FullName);
        result.ExpiresAt.Should().BeAfter(DateTime.UtcNow);
        result.TokenType.Should().Be("Bearer");
    }

    [Fact]
    public async Task Register_WithValidData_ShouldReturnRolesAndPermissions()
    {
        // Arrange - Register user without tenant info (will create new tenant and become Administrator)
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            "Test@123456",
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Roles.Should().NotBeNull();
        // First user in a new tenant becomes Administrator
        result.Roles.Should().Contain("Administrator");
        result.Tenant.Should().NotBeNull();
        result.Tenant.Id.Should().NotBeEmpty();
        result.Tenant.Name.Should().NotBeNullOrEmpty();
        result.Tenant.Slug.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task Register_InExistingTenant_SecondUser_ShouldHaveUserRole()
    {
        // Arrange - First user creates tenant and becomes Administrator
        var tenantName = Faker.Company.CompanyName();
        var firstUser = await RegisterUserInNewTenantAsync(tenantName: tenantName);

        // Act - Register second user in the same tenant
        var secondUserEmail = Faker.Internet.Email();
        var command = new RegisterCommand(
            secondUserEmail,
            "Test@123456",
            Faker.Name.FullName(),
            null,
            firstUser.Tenant.Slug);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Roles.Should().Contain("User");
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.Permissions.Should().Contain("TodoItems.View");
        result.Permissions.Should().Contain("TodoItems.Create");
        result.Tenant.Id.Should().Be(firstUser.Tenant.Id);
    }

    [Fact]
    public async Task Register_WithTenantName_ShouldCreateNewTenant()
    {
        // Arrange
        var tenantName = "My Test Company";
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            "Test@123456",
            Faker.Name.FullName(),
            tenantName);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Tenant.Should().NotBeNull();
        result.Tenant.Name.Should().Be(tenantName);
        result.Tenant.Slug.Should().Contain("my-test-company");
        result.Roles.Should().Contain("Administrator");
    }

    [Fact]
    public async Task Register_WithInvalidTenantSlug_ShouldReturn422()
    {
        // Arrange
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            "Test@123456",
            Faker.Name.FullName(),
            null,
            "non-existent-tenant-slug");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_ShouldReturn400()
    {
        // Arrange
        var email = Faker.Internet.Email();
        await RegisterUserAsync(email);

        var command = new RegisterCommand(
            email,
            "Test@123456",
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("invalid-email")]
    [InlineData("@invalid.com")]
    [InlineData("test@")]
    public async Task Register_WithInvalidEmail_ShouldReturn400(string invalidEmail)
    {
        // Arrange
        var command = new RegisterCommand(
            invalidEmail,
            "Test@123456",
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("short")]
    [InlineData("nouppercase1!")]
    [InlineData("NOLOWERCASE1!")]
    [InlineData("NoDigits!")]
    public async Task Register_WithWeakPassword_ShouldReturn400(string weakPassword)
    {
        // Arrange
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            weakPassword,
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithMissingEmail_ShouldReturn400()
    {
        // Arrange
        var command = new RegisterCommand(
            "",
            "Test@123456",
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithMissingPassword_ShouldReturn400()
    {
        // Arrange
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            "",
            Faker.Name.FullName());

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Register_WithEmptyFullName_ShouldReturn400()
    {
        // Arrange - FullName is required by the validator
        var command = new RegisterCommand(
            Faker.Internet.Email(),
            "Test@123456",
            "");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);

        // Assert - Registration fails with empty FullName (validation error)
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region Login Tests

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnToken()
    {
        // Arrange
        var email = Faker.Internet.Email();
        var password = "Test@123456";
        await RegisterUserAsync(email, password);

        var command = new LoginCommand(email, password);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Token.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(email);
        result.TokenType.Should().Be("Bearer");
    }

    [Fact]
    public async Task Login_WithValidCredentials_ShouldReturnRolesAndTenantInfo()
    {
        // Arrange - Create tenant first, then second user to test User role
        var tenantName = Faker.Company.CompanyName();
        var firstUser = await RegisterUserInNewTenantAsync(tenantName: tenantName);

        var email = Faker.Internet.Email();
        var password = "Test@123456";
        await RegisterUserInExistingTenantAsync(firstUser.Tenant.Slug, email, password);

        var command = new LoginCommand(email, password);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        result.Should().NotBeNull();
        result!.Roles.Should().NotBeNull();
        result.Roles.Should().Contain("User");
        result.Permissions.Should().NotBeNull();
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.Permissions.Should().Contain("TodoItems.View");
        result.Permissions.Should().Contain("TodoItems.Create");
        result.Tenant.Should().NotBeNull();
        result.Tenant.Id.Should().Be(firstUser.Tenant.Id);
    }

    [Fact]
    public async Task Login_WithNonExistentEmail_ShouldReturn401()
    {
        // Arrange
        var command = new LoginCommand("nonexistent@example.com", "Test@123456");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ShouldReturn401()
    {
        // Arrange
        var email = Faker.Internet.Email();
        await RegisterUserAsync(email, "Test@123456");

        var command = new LoginCommand(email, "WrongPassword@123");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Login_WithMissingEmail_ShouldReturn400()
    {
        // Arrange
        var command = new LoginCommand("", "Test@123456");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert - Empty email fails validation
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_WithMissingPassword_ShouldReturn400()
    {
        // Arrange
        var command = new LoginCommand(Faker.Internet.Email(), "");

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);

        // Assert - Empty password fails validation
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region GetMe Tests

    [Fact]
    public async Task GetMe_WithValidToken_ShouldReturnCurrentUserWithTenantInfo()
    {
        // Arrange - Create a tenant, then second user to test User role
        var tenantName = Faker.Company.CompanyName();
        var firstUser = await RegisterUserInNewTenantAsync(tenantName: tenantName);

        var email = Faker.Internet.Email();
        var fullName = Faker.Name.FullName();
        var authResponse = await RegisterUserInExistingTenantAsync(firstUser.Tenant.Slug, email, fullName: fullName);
        SetAuthorizationHeader(authResponse.Token);

        // Act
        var response = await Client.GetAsync("/api/v1/auth/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        result.Should().NotBeNull();
        result!.UserId.Should().NotBeNullOrEmpty();
        result.Email.Should().Be(email);
        result.FullName.Should().Be(fullName);
        result.Roles.Should().NotBeNull();
        result.Roles.Should().Contain("User");
        result.Permissions.Should().NotBeNull();
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.IsAdministrator.Should().BeFalse();
        result.Tenant.Should().NotBeNull();
        result.Tenant.Id.Should().Be(firstUser.Tenant.Id);
    }

    [Fact]
    public async Task GetMe_AsAdmin_ShouldReturnAllPermissionsAndIsAdministratorTrue()
    {
        // Arrange - Create a fresh admin user (first user in new tenant)
        var adminEmail = Faker.Internet.Email();
        var authResponse = await RegisterUserInNewTenantAsync(adminEmail);
        SetAuthorizationHeader(authResponse.Token);

        // Act
        var response = await Client.GetAsync("/api/v1/auth/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        result.Should().NotBeNull();
        result!.Email.Should().Be(adminEmail);
        result.Roles.Should().Contain("Administrator");
        result.IsAdministrator.Should().BeTrue();
        result.Permissions.Should().NotBeNull();
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.Permissions.Should().Contain("Users.ManageRoles");
        result.Permissions.Should().Contain("Users.ManagePermissions");
        result.Tenant.Should().NotBeNull();
        result.Tenant.Id.Should().NotBeEmpty();
    }

    [Fact]
    public async Task GetMe_WithoutToken_ShouldReturn401()
    {
        // Arrange
        ClearAuthorizationHeader();

        // Act
        var response = await Client.GetAsync("/api/v1/auth/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion
}
