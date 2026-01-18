using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bogus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Application.Features.Users.Commands.CreateUser;
using TodoApp.Infrastructure.Data;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.IntegrationTests.Fixtures;

public abstract class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly Faker Faker;

    // Admin credentials (registered user always becomes Administrator of their own tenant)
    protected const string AdminEmail = "admin@todoapp.com";
    protected const string AdminPassword = "Admin123!";
    protected const string AdminFullName = "Administrator";
    protected const string DefaultTenantName = "Default Tenant";

    private static readonly SemaphoreSlim _initLock = new(1, 1);

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
        Faker = new Faker("pt_BR");

        // Ensure test admin user is created
        EnsureTestUsersCreatedAsync().GetAwaiter().GetResult();
    }

    private async Task EnsureTestUsersCreatedAsync()
    {
        await _initLock.WaitAsync();
        try
        {
            // Check if admin user already exists in database
            using var scope = Factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var adminExists = await db.Users.AnyAsync(u => u.Email == AdminEmail);

            if (adminExists) return;

            // Register admin with a new tenant (becomes Administrator)
            var adminCommand = new RegisterCommand(AdminEmail, AdminPassword, AdminFullName, DefaultTenantName);
            await Client.PostAsJsonAsync("/api/v1/auth/register", adminCommand);
        }
        finally
        {
            _initLock.Release();
        }
    }

    protected async Task<AuthResponse> RegisterUserAsync(string? email = null, string? password = null, string? fullName = null, string? tenantName = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";
        fullName ??= Faker.Name.FullName();

        var command = new RegisterCommand(email, password, fullName, tenantName);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return result!;
    }

    protected async Task<AuthResponse> RegisterUserInNewTenantAsync(string? email = null, string? password = null, string? fullName = null, string? tenantName = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";
        fullName ??= Faker.Name.FullName();
        tenantName ??= Faker.Company.CompanyName();

        return await RegisterUserAsync(email, password, fullName, tenantName);
    }

    protected async Task<AuthResponse> LoginUserAsync(string email, string password)
    {
        var command = new LoginCommand(email, password);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/login", command);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return result!;
    }

    protected async Task<AuthResponse> LoginAsAdminAsync()
    {
        return await LoginUserAsync(AdminEmail, AdminPassword);
    }

    protected async Task<HttpClient> CreateAdminClientAsync()
    {
        var authResponse = await LoginAsAdminAsync();
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResponse.Token);
        return client;
    }

    /// <summary>
    /// Creates a regular (non-admin) user in the default tenant and returns an authenticated client.
    /// The user is created via the admin API and has the "User" role by default.
    /// </summary>
    protected async Task<HttpClient> CreateRegularUserClientAsync(string? email = null, string? password = null, string? fullName = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";
        fullName ??= Faker.Name.FullName();

        // Use admin to create a regular user in the same tenant
        var adminClient = await CreateAdminClientAsync();
        var createCommand = new CreateUserCommand(email, password, fullName);
        var createResponse = await adminClient.PostAsJsonAsync("/api/v1/users", createCommand);
        createResponse.EnsureSuccessStatusCode();

        // Login as the newly created user
        var authResponse = await LoginUserAsync(email, password);

        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResponse.Token);
        return client;
    }

    protected async Task<HttpClient> CreateAuthenticatedClientAsync(string? email = null, string? password = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";

        var authResponse = await RegisterUserAsync(email, password);

        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResponse.Token);

        return client;
    }

    protected void SetAuthorizationHeader(string token)
    {
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected void ClearAuthorizationHeader()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }

    protected async Task ResetDatabaseAsync()
    {
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        db.TodoItems.RemoveRange(db.TodoItems);
        db.TodoLists.RemoveRange(db.TodoLists);
        await db.SaveChangesAsync();
    }
}
