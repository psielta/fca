using System.Net.Http.Headers;
using System.Net.Http.Json;
using Bogus;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Infrastructure.Data;

namespace TodoApp.IntegrationTests.Fixtures;

public abstract class IntegrationTestBase : IClassFixture<CustomWebApplicationFactory>
{
    protected readonly CustomWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly Faker Faker;

    // Admin credentials (seeded by ApplicationDbContextInitializer)
    protected const string AdminEmail = "admin@todoapp.com";
    protected const string AdminPassword = "Admin123!";

    // Default user credentials (seeded by ApplicationDbContextInitializer)
    protected const string DefaultUserEmail = "user@todoapp.com";
    protected const string DefaultUserPassword = "User123!";

    protected IntegrationTestBase(CustomWebApplicationFactory factory)
    {
        Factory = factory;
        Client = factory.CreateClient();
        Faker = new Faker("pt_BR");
    }

    protected async Task<AuthResponse> RegisterUserAsync(string? email = null, string? password = null, string? fullName = null)
    {
        email ??= Faker.Internet.Email();
        password ??= "Test@123456";
        fullName ??= Faker.Name.FullName();

        var command = new RegisterCommand(email, password, fullName);

        var response = await Client.PostAsJsonAsync("/api/v1/auth/register", command);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<AuthResponse>();
        return result!;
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
