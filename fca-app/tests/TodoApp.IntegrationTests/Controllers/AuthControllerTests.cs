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
        result!.Roles.Should().NotBeNull();
        result.Roles.Should().Contain("User");
        result.Permissions.Should().NotBeNull();
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.Permissions.Should().Contain("TodoItems.View");
        result.Permissions.Should().Contain("TodoItems.Create");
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
    public async Task Login_WithValidCredentials_ShouldReturnRolesAndPermissions()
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
        result!.Roles.Should().NotBeNull();
        result.Roles.Should().Contain("User");
        result.Permissions.Should().NotBeNull();
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.Permissions.Should().Contain("TodoItems.View");
        result.Permissions.Should().Contain("TodoItems.Create");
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
    public async Task GetMe_WithValidToken_ShouldReturnCurrentUser()
    {
        // Arrange
        var email = Faker.Internet.Email();
        var fullName = Faker.Name.FullName();
        var authResponse = await RegisterUserAsync(email, fullName: fullName);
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
    }

    [Fact]
    public async Task GetMe_AsAdmin_ShouldReturnAllPermissionsAndIsAdministratorTrue()
    {
        // Arrange
        var authResponse = await LoginAsAdminAsync();
        SetAuthorizationHeader(authResponse.Token);

        // Act
        var response = await Client.GetAsync("/api/v1/auth/me");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();
        result.Should().NotBeNull();
        result!.Email.Should().Be(AdminEmail);
        result.Roles.Should().Contain("Administrator");
        result.IsAdministrator.Should().BeTrue();
        result.Permissions.Should().NotBeNull();
        result.Permissions.Should().Contain("TodoLists.View");
        result.Permissions.Should().Contain("TodoLists.Create");
        result.Permissions.Should().Contain("Users.ManageRoles");
        result.Permissions.Should().Contain("Users.ManagePermissions");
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
