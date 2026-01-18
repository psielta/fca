using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bogus;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Infrastructure.Data;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.IntegrationTests.Fixtures;

public abstract class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly Faker Faker;

    // Admin credentials (first registered user in default tenant becomes Administrator)
    protected const string AdminEmail = "admin@todoapp.com";
    protected const string AdminPassword = "Admin123!";
    protected const string AdminFullName = "Administrator";
    protected const string DefaultTenantName = "Default Tenant";

    // Default user credentials (second registered user in same tenant becomes User)
    protected const string DefaultUserEmail = "user@todoapp.com";
    protected const string DefaultUserPassword = "User123!";
    protected const string DefaultUserFullName = "Default User";

    private static readonly SemaphoreSlim _initLock = new(1, 1);

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
        Faker = new Faker("pt_BR");

        // Ensure test users are created (first user = Admin, second = User in same tenant)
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

            // Register admin first with a new tenant (becomes Administrator)
            var adminCommand = new RegisterCommand(AdminEmail, AdminPassword, AdminFullName, DefaultTenantName);
            var adminResponse = await Client.PostAsJsonAsync("/api/v1/auth/register", adminCommand);

            if (adminResponse.IsSuccessStatusCode)
            {
                var adminResult = await adminResponse.Content.ReadFromJsonAsync<AuthResponse>();
                var defaultTenantSlug = adminResult?.Tenant.Slug;

                // Register default user second in the same tenant (becomes User)
                var userCommand = new RegisterCommand(DefaultUserEmail, DefaultUserPassword, DefaultUserFullName, null, defaultTenantSlug);
                await Client.PostAsJsonAsync("/api/v1/auth/register", userCommand);
            }
        }
        finally
        {
            _initLock.Release();
        }
    }

    protected async Task<AuthResponse> RegisterUserAsync(string? email = null, string? password = null, string? fullName = null, string? tenantName = null, string? tenantSlug = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";
        fullName ??= Faker.Name.FullName();

        var command = new RegisterCommand(email, password, fullName, tenantName, tenantSlug);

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

    protected async Task<AuthResponse> RegisterUserInExistingTenantAsync(string tenantSlug, string? email = null, string? password = null, string? fullName = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";
        fullName ??= Faker.Name.FullName();

        return await RegisterUserAsync(email, password, fullName, null, tenantSlug);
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

    protected async Task<AuthResponse> LoginAsDefaultUserAsync()
    {
        return await LoginUserAsync(DefaultUserEmail, DefaultUserPassword);
    }

    protected async Task<HttpClient> CreateAdminClientAsync()
    {
        var authResponse = await LoginAsAdminAsync();
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", authResponse.Token);
        return client;
    }

    protected async Task<HttpClient> CreateDefaultUserClientAsync()
    {
        var authResponse = await LoginAsDefaultUserAsync();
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
