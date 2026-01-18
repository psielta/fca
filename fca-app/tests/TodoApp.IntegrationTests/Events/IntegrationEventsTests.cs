using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TodoApp.Application.Common.Events;
using TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;
using TodoApp.Infrastructure.Data;
using TodoApp.IntegrationTests.Fixtures;

namespace TodoApp.IntegrationTests.Events;

public class IntegrationEventsTests : IntegrationTestBase
{
    public IntegrationEventsTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    #region TodoList Events

    [Fact]
    public async Task CreateTodoList_ShouldSaveCreatedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var title = Faker.Lorem.Sentence(3);
        var description = Faker.Lorem.Paragraph();
        var command = new CreateTodoListCommand(title, description);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<CreateTodoListResponse>();
        result.Should().NotBeNull();

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoListCreatedIntegrationEvent) &&
                                      e.Payload.Contains(result!.Id.ToString()));

        outboxEvent.Should().NotBeNull("TodoListCreatedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull("Event should not be processed yet (OutboxProcessor is disabled in tests)");
        outboxEvent.TenantId.Should().NotBeEmpty();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoListCreatedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoListId.Should().Be(result!.Id);
        payload.Title.Should().Be(title);
        payload.Description.Should().Be(description);
    }

    [Fact]
    public async Task UpdateTodoList_ShouldSaveUpdatedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Original Title", "Original Description");

        var command = new UpdateTodoListCommand(listId, "Updated Title", "Updated Description");

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todolists/{listId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoListUpdatedIntegrationEvent) &&
                                      e.Payload.Contains(listId.ToString()));

        outboxEvent.Should().NotBeNull("TodoListUpdatedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoListUpdatedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoListId.Should().Be(listId);
        payload.Title.Should().Be("Updated Title");
        payload.Description.Should().Be("Updated Description");
    }

    [Fact]
    public async Task DeleteTodoList_ShouldSaveDeletedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "List to Delete");

        // Act
        var response = await client.DeleteAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoListDeletedIntegrationEvent) &&
                                      e.Payload.Contains(listId.ToString()));

        outboxEvent.Should().NotBeNull("TodoListDeletedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoListDeletedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoListId.Should().Be(listId);
    }

    #endregion

    #region TodoItem Events

    [Fact]
    public async Task CreateTodoItem_ShouldSaveCreatedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Test List");

        var title = Faker.Lorem.Sentence(3);
        var description = Faker.Lorem.Paragraph();
        var dueDate = DateTime.UtcNow.AddDays(7);
        var priority = TodoPriority.High;

        var command = new CreateTodoItemCommand(listId, title, description, dueDate, priority);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todoitems", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var result = await response.Content.ReadFromJsonAsync<CreateTodoItemResponse>();
        result.Should().NotBeNull();

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoItemCreatedIntegrationEvent) &&
                                      e.Payload.Contains(result!.Id.ToString()));

        outboxEvent.Should().NotBeNull("TodoItemCreatedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoItemCreatedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoItemId.Should().Be(result!.Id);
        payload.TodoListId.Should().Be(listId);
        payload.Title.Should().Be(title);
        payload.Description.Should().Be(description);
        payload.Priority.Should().Be(priority.ToString());
    }

    [Fact]
    public async Task UpdateTodoItem_ShouldSaveUpdatedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Test List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Original Item", "Original Description");

        var command = new UpdateTodoItemCommand(itemId, "Updated Item", "Updated Description", DateTime.UtcNow.AddDays(14), TodoPriority.Critical);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todoitems/{itemId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoItemUpdatedIntegrationEvent) &&
                                      e.Payload.Contains(itemId.ToString()));

        outboxEvent.Should().NotBeNull("TodoItemUpdatedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoItemUpdatedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoItemId.Should().Be(itemId);
        payload.Title.Should().Be("Updated Item");
        payload.Description.Should().Be("Updated Description");
        payload.Priority.Should().Be(TodoPriority.Critical.ToString());
    }

    [Fact]
    public async Task CompleteTodoItem_ShouldSaveCompletedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Test List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Item to Complete");

        // Act
        var response = await client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoItemCompletedIntegrationEvent) &&
                                      e.Payload.Contains(itemId.ToString()));

        outboxEvent.Should().NotBeNull("TodoItemCompletedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoItemCompletedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoItemId.Should().Be(itemId);
        payload.TodoListId.Should().Be(listId);
        payload.CompletedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    [Fact]
    public async Task DeleteTodoItem_ShouldSaveDeletedEventToOutbox()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Test List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Item to Delete");

        // Act
        var response = await client.DeleteAsync($"/api/v1/todoitems/{itemId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify event was saved to outbox
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var outboxEvent = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.EventType == nameof(TodoItemDeletedIntegrationEvent) &&
                                      e.Payload.Contains(itemId.ToString()));

        outboxEvent.Should().NotBeNull("TodoItemDeletedIntegrationEvent should be saved to outbox");
        outboxEvent!.ProcessedAt.Should().BeNull();

        // Verify payload contains correct data
        var payload = JsonSerializer.Deserialize<TodoItemDeletedIntegrationEvent>(outboxEvent.Payload,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        payload.Should().NotBeNull();
        payload!.TodoItemId.Should().Be(itemId);
        payload.TodoListId.Should().Be(listId);
    }

    #endregion

    #region Event Isolation (Multi-Tenancy)

    [Fact]
    public async Task CreateTodoList_ShouldSaveEventWithCorrectTenantId()
    {
        // Arrange - Create two users in different tenants
        var authResponse1 = await RegisterUserInNewTenantAsync(tenantName: "Tenant One");
        var authResponse2 = await RegisterUserInNewTenantAsync(tenantName: "Tenant Two");

        var client1 = Factory.CreateClient();
        client1.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse1.Token);

        var client2 = Factory.CreateClient();
        client2.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", authResponse2.Token);

        // Act - Create TodoLists in each tenant
        var listId1 = await TestDataHelper.CreateTodoListAsync(client1, "Tenant One List");
        var listId2 = await TestDataHelper.CreateTodoListAsync(client2, "Tenant Two List");

        // Assert - Verify events have correct tenant IDs
        using var scope = Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        var event1 = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.Payload.Contains(listId1.ToString()));
        var event2 = await db.IntegrationEventOutbox
            .FirstOrDefaultAsync(e => e.Payload.Contains(listId2.ToString()));

        event1.Should().NotBeNull();
        event2.Should().NotBeNull();

        // Events should have different tenant IDs
        event1!.TenantId.Should().NotBe(event2!.TenantId);

        // Verify tenant IDs match the respective tenant
        event1.TenantId.Should().Be(authResponse1.Tenant!.Id);
        event2.TenantId.Should().Be(authResponse2.Tenant!.Id);
    }

    #endregion
}
