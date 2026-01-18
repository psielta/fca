using System.Text.Json;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TodoApp.Application.Common.Events;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Domain.Entities;
using TodoApp.Domain.Enums;
using TodoApp.Infrastructure.Data;
using TodoApp.Infrastructure.Messaging;
using TodoApp.IntegrationTests.Fixtures;

namespace TodoApp.IntegrationTests.Events;

[Collection("Integration")]
public class ClientEventsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ClientEventsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProcessClientEvent_ShouldCreateTodoItem()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        // Create a TodoList first
        var tenant = await context.Tenants.FirstAsync();
        var todoList = TodoList.Create("Test List", "Description", "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = Guid.NewGuid(),
            EventType = "TodoItemCreated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Client Created Task",
                Description = "Created offline",
                DueDate = (DateTime?)null,
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert
        var createdItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == clientEvent.EntityId);

        createdItem.Should().NotBeNull();
        createdItem!.Title.Should().Be("Client Created Task");
        createdItem.Description.Should().Be("Created offline");
        createdItem.Priority.Should().Be(TodoPriority.Medium);
        createdItem.TodoListId.Should().Be(todoList.Id);

        // Verify idempotency record
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
        processed!.ClientId.Should().Be(clientEvent.ClientId);
    }

    [Fact]
    public async Task ProcessClientEvent_ShouldHandleIdempotency()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var todoList = TodoList.Create("Idempotency Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var eventId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = entityId,
            EventType = "TodoItemCreated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Idempotent Task",
                Description = "First create",
                Priority = TodoPriority.Low,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act - Process first time
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Modify the event payload (simulating duplicate with different data)
        var duplicateEvent = clientEvent with
        {
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Modified Title",
                Description = "Should not be applied",
                Priority = TodoPriority.High,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };
        var duplicateJson = JsonSerializer.Serialize(duplicateEvent, JsonOptions);

        // Process second time (should be idempotent)
        await processor.ProcessAsync(duplicateJson, CancellationToken.None);

        // Assert - Only one item created with original data
        var items = await context.TodoItems
            .IgnoreQueryFilters()
            .Where(x => x.Id == entityId)
            .ToListAsync();

        items.Should().HaveCount(1);
        items[0].Title.Should().Be("Idempotent Task"); // Original title
        items[0].Description.Should().Be("First create"); // Original description

        // Only one processed record
        var processedCount = await context.ProcessedClientEvents
            .CountAsync(x => x.EventId == eventId);
        processedCount.Should().Be(1);
    }

    [Fact]
    public async Task ProcessClientEvent_ShouldResolveConflict_LastWriteWins()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var todoList = TodoList.Create("Conflict Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        // Create existing item (server version)
        var itemId = Guid.NewGuid();
        var existingItem = TodoItem.Create("Server Title", "Server Description", null, TodoPriority.Medium, todoList.Id);
        SetEntityId(existingItem, itemId);
        SetEntityTenantId(existingItem, tenant.Id);
        context.TodoItems.Add(existingItem);
        await context.SaveChangesAsync();

        // Refresh to get the UpdatedAt timestamp
        context.Entry(existingItem).State = EntityState.Detached;
        var serverItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == itemId);
        var serverUpdatedAt = serverItem.UpdatedAt ?? serverItem.CreatedAt;

        // Client event with OLDER timestamp (should be ignored)
        var olderClientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = itemId,
            EventType = "TodoItemUpdated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = serverUpdatedAt.AddMinutes(-5), // 5 minutes BEFORE server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Old Client Title",
                Description = "Old Client Description",
                Priority = TodoPriority.Low,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var olderJson = JsonSerializer.Serialize(olderClientEvent, JsonOptions);

        // Act - Process older event
        await processor.ProcessAsync(olderJson, CancellationToken.None);

        // Assert - Server version should be preserved
        context.Entry(serverItem).State = EntityState.Detached;
        var afterOlderUpdate = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == itemId);

        afterOlderUpdate.Title.Should().Be("Server Title"); // Unchanged
        afterOlderUpdate.Description.Should().Be("Server Description"); // Unchanged

        // Now test with NEWER timestamp (should be applied)
        var newerClientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = itemId,
            EventType = "TodoItemUpdated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 2,
            ClientTimestamp = serverUpdatedAt.AddMinutes(5), // 5 minutes AFTER server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "New Client Title",
                Description = "New Client Description",
                Priority = TodoPriority.High,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var newerJson = JsonSerializer.Serialize(newerClientEvent, JsonOptions);

        // Act - Process newer event
        await processor.ProcessAsync(newerJson, CancellationToken.None);

        // Assert - Client version should be applied
        context.Entry(afterOlderUpdate).State = EntityState.Detached;
        var afterNewerUpdate = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == itemId);

        afterNewerUpdate.Title.Should().Be("New Client Title"); // Updated
        afterNewerUpdate.Description.Should().Be("New Client Description"); // Updated
        afterNewerUpdate.Priority.Should().Be(TodoPriority.High); // Updated
    }

    [Fact]
    public async Task ProcessClientEvent_ShouldPublishConfirmationWithOrigin()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = scope.ServiceProvider.GetRequiredService<ClientEventProcessor>();

        var tenant = await context.Tenants.FirstAsync();
        var todoList = TodoList.Create("Origin Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var clientId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = entityId,
            EventType = "TodoItemCreated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = clientId,
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Origin Tracking Task",
                Description = "Test origin fields",
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Check outbox for integration event with origin fields
        // Filter by EntityId to avoid picking up entries from other tests
        var entityIdString = entityId.ToString();
        var outboxEntry = await context.IntegrationEventOutbox
            .FirstOrDefaultAsync(x => x.EventType == "TodoItemCreatedIntegrationEvent"
                && x.Payload.Contains(entityIdString));

        outboxEntry.Should().NotBeNull();

        var payload = JsonSerializer.Deserialize<JsonElement>(outboxEntry!.Payload);
        payload.TryGetProperty("originClientId", out var originClientIdProp).Should().BeTrue();
        payload.TryGetProperty("originEventId", out var originEventIdProp).Should().BeTrue();

        var originClientIdValue = originClientIdProp.GetString();
        var originEventIdValue = originEventIdProp.GetString();

        originClientIdValue.Should().Be(clientId.ToString());
        originEventIdValue.Should().Be(eventId.ToString());
    }

    [Fact]
    public async Task ProcessClientEvent_ShouldIsolateTenants()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var differentTenantId = Guid.NewGuid(); // Non-existent tenant

        var todoList = TodoList.Create("Tenant Isolation List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        // Client event for a DIFFERENT tenant trying to create item in OUR tenant's list
        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = Guid.NewGuid(),
            EventType = "TodoItemCreated",
            UserId = "malicious-user",
            TenantId = differentTenantId, // Different tenant
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Malicious Task",
                Description = "Should not be created",
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id, // Trying to use our list
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Item should NOT be created (TodoList not found for that tenant)
        var createdItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == clientEvent.EntityId);

        createdItem.Should().BeNull();

        // No processed event record since it failed
        var processedCount = await context.ProcessedClientEvents
            .CountAsync(x => x.EventId == clientEvent.EventId);
        processedCount.Should().Be(0);
    }

    #region TodoList Event Tests

    [Fact]
    public async Task ProcessClientEvent_TodoListCreated_ShouldCreateTodoList()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var listId = Guid.NewGuid();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = listId,
            EventType = "TodoListCreated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Client Created List",
                Description = "Created offline from mobile"
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert
        var createdList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == listId);

        createdList.Should().NotBeNull();
        createdList!.Title.Should().Be("Client Created List");
        createdList.Description.Should().Be("Created offline from mobile");
        createdList.TenantId.Should().Be(tenant.Id);
        createdList.UserId.Should().Be("test-user");

        // Verify idempotency record
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
        processed!.EventType.Should().Be("TodoListCreated");
    }

    [Fact]
    public async Task ProcessClientEvent_TodoListUpdated_ShouldUpdateTodoList()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create existing list
        var todoList = TodoList.Create("Original Title", "Original Description", "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        // Detach to get fresh data
        context.Entry(todoList).State = EntityState.Detached;
        var existingList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoList.Id);
        var serverUpdatedAt = existingList.UpdatedAt ?? existingList.CreatedAt;

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoList.Id,
            EventType = "TodoListUpdated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = serverUpdatedAt.AddMinutes(5), // Newer than server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Updated Title",
                Description = "Updated Description"
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert
        context.Entry(existingList).State = EntityState.Detached;
        var updatedList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoList.Id);

        updatedList.Title.Should().Be("Updated Title");
        updatedList.Description.Should().Be("Updated Description");

        // Verify idempotency record
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
        processed!.EventType.Should().Be("TodoListUpdated");
    }

    [Fact]
    public async Task ProcessClientEvent_TodoListDeleted_ShouldSoftDeleteTodoList()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create existing list
        var todoList = TodoList.Create("List To Delete", "Will be deleted", "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoList.Id,
            EventType = "TodoListDeleted",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "List To Delete",
                Description = (string?)null
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - List should be soft-deleted
        context.Entry(todoList).State = EntityState.Detached;
        var deletedList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoList.Id);

        deletedList.IsDeleted.Should().BeTrue();
        deletedList.DeletedAt.Should().NotBeNull();
        deletedList.DeletedBy.Should().Be("test-user");

        // Should not appear in normal queries
        var normalQuery = await context.TodoLists
            .FirstOrDefaultAsync(x => x.Id == todoList.Id);
        normalQuery.Should().BeNull();

        // Verify idempotency record
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
        processed!.EventType.Should().Be("TodoListDeleted");
    }

    #endregion

    #region TodoItem Additional Event Tests

    [Fact]
    public async Task ProcessClientEvent_TodoItemCompleted_ShouldMarkItemAsCompleted()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create TodoList and TodoItem
        var todoList = TodoList.Create("Complete Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var todoItem = TodoItem.Create("Task to Complete", "Description", null, TodoPriority.Medium, todoList.Id);
        SetEntityTenantId(todoItem, tenant.Id);
        context.TodoItems.Add(todoItem);
        await context.SaveChangesAsync();

        // Verify item is not completed initially
        todoItem.IsCompleted.Should().BeFalse();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoItem.Id,
            EventType = "TodoItemCompleted",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Task to Complete",
                Description = "Description",
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id,
                IsCompleted = true
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert
        context.Entry(todoItem).State = EntityState.Detached;
        var completedItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoItem.Id);

        completedItem.IsCompleted.Should().BeTrue();
        completedItem.CompletedAt.Should().NotBeNull();

        // Verify idempotency record
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
        processed!.EventType.Should().Be("TodoItemCompleted");
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemCompleted_ShouldUncompleteItem()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create TodoList and completed TodoItem
        var todoList = TodoList.Create("Uncomplete Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var todoItem = TodoItem.Create("Completed Task", "Description", null, TodoPriority.Medium, todoList.Id);
        SetEntityTenantId(todoItem, tenant.Id);
        todoItem.Complete(); // Mark as completed
        context.TodoItems.Add(todoItem);
        await context.SaveChangesAsync();

        // Verify item is completed initially
        todoItem.IsCompleted.Should().BeTrue();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoItem.Id,
            EventType = "TodoItemCompleted",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Completed Task",
                Description = "Description",
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id,
                IsCompleted = false // Uncomplete
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert
        context.Entry(todoItem).State = EntityState.Detached;
        var uncompletedItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoItem.Id);

        uncompletedItem.IsCompleted.Should().BeFalse();
        uncompletedItem.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemDeleted_ShouldSoftDeleteItem()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create TodoList and TodoItem
        var todoList = TodoList.Create("Delete Item Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var todoItem = TodoItem.Create("Item to Delete", "Will be deleted", null, TodoPriority.Low, todoList.Id);
        SetEntityTenantId(todoItem, tenant.Id);
        context.TodoItems.Add(todoItem);
        await context.SaveChangesAsync();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoItem.Id,
            EventType = "TodoItemDeleted",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Item to Delete",
                Description = "Will be deleted",
                Priority = TodoPriority.Low,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Item should be soft-deleted
        context.Entry(todoItem).State = EntityState.Detached;
        var deletedItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoItem.Id);

        deletedItem.IsDeleted.Should().BeTrue();
        deletedItem.DeletedAt.Should().NotBeNull();
        deletedItem.DeletedBy.Should().Be("test-user");

        // Should not appear in normal queries
        var normalQuery = await context.TodoItems
            .FirstOrDefaultAsync(x => x.Id == todoItem.Id);
        normalQuery.Should().BeNull();

        // Verify idempotency record
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
        processed!.EventType.Should().Be("TodoItemDeleted");
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemDeleted_AlreadyDeleted_ShouldSucceed()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create TodoList and already deleted TodoItem
        var todoList = TodoList.Create("Already Deleted Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var todoItem = TodoItem.Create("Already Deleted Item", null, null, TodoPriority.Low, todoList.Id);
        SetEntityTenantId(todoItem, tenant.Id);
        todoItem.SoftDelete("previous-user"); // Already deleted
        context.TodoItems.Add(todoItem);
        await context.SaveChangesAsync();

        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoItem.Id,
            EventType = "TodoItemDeleted",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Already Deleted Item",
                Priority = TodoPriority.Low,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act - Should not throw
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Item should still be deleted (original delete preserved)
        context.Entry(todoItem).State = EntityState.Detached;
        var stillDeletedItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoItem.Id);

        stillDeletedItem.IsDeleted.Should().BeTrue();
        stillDeletedItem.DeletedBy.Should().Be("previous-user"); // Original deleter preserved

        // Idempotency record should be created (event was handled successfully)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
    }

    #endregion

    #region Error Handling Tests

    [Fact]
    public async Task ProcessClientEvent_InvalidJson_ShouldNotThrow()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var invalidJson = "{ this is not valid json }}}";

        // Act - Should not throw
        var exception = await Record.ExceptionAsync(() =>
            processor.ProcessAsync(invalidJson, CancellationToken.None));

        // Assert
        exception.Should().BeNull();

        // No records should be created
        var processedCount = await context.ProcessedClientEvents.CountAsync();
        // Count should not increase (we don't know the initial count, so just verify no exception)
    }

    [Fact]
    public async Task ProcessClientEvent_EmptyJson_ShouldNotThrow()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        // Act - Should not throw
        var exception = await Record.ExceptionAsync(() =>
            processor.ProcessAsync("", CancellationToken.None));

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_NullJson_ShouldNotThrow()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        // Act - Should not throw
        var exception = await Record.ExceptionAsync(() =>
            processor.ProcessAsync("null", CancellationToken.None));

        // Assert
        exception.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_UnknownEventType_ShouldNotCreateRecords()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var eventId = Guid.NewGuid();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = Guid.NewGuid(),
            EventType = "UnknownEventType", // Invalid event type
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new { Title = "Test" }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - No idempotency record should be created for unknown events
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemCreated_NonExistentTodoList_ShouldFail()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var nonExistentListId = Guid.NewGuid();
        var eventId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = entityId,
            EventType = "TodoItemCreated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Orphan Task",
                Description = "Task without parent list",
                Priority = TodoPriority.Medium,
                TodoListId = nonExistentListId, // Non-existent list
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Item should NOT be created
        var createdItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == entityId);
        createdItem.Should().BeNull();

        // No idempotency record (event failed)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemCreated_TodoListFromDifferentTenant_ShouldFail()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var attackerTenantId = Guid.NewGuid();

        // Create a TodoList that belongs to the legitimate tenant
        var legitimateList = TodoList.Create("Legitimate List", null, "legitimate-user");
        SetEntityTenantId(legitimateList, tenant.Id);
        context.TodoLists.Add(legitimateList);
        await context.SaveChangesAsync();

        var eventId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        // Attacker tries to create an item in the legitimate list using their own tenant ID
        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = entityId,
            EventType = "TodoItemCreated",
            UserId = "attacker-user",
            TenantId = attackerTenantId, // Attacker's tenant
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Malicious Item",
                Description = "Trying to inject into another tenant's list",
                Priority = TodoPriority.Medium,
                TodoListId = legitimateList.Id, // Legitimate tenant's list
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Item should NOT be created (tenant mismatch)
        var createdItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == entityId);
        createdItem.Should().BeNull();

        // No idempotency record (event failed due to security check)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemUpdated_NonExistentItem_ShouldFail()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var nonExistentItemId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var todoList = TodoList.Create("Update Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = nonExistentItemId, // Non-existent item
            EventType = "TodoItemUpdated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Updated Title",
                Description = "Updated Description",
                Priority = TodoPriority.High,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - No idempotency record (event failed)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemCompleted_NonExistentItem_ShouldFail()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var nonExistentItemId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var todoList = TodoList.Create("Complete Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = nonExistentItemId, // Non-existent item
            EventType = "TodoItemCompleted",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Non-existent Task",
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id,
                IsCompleted = true
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - No idempotency record (event failed)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoListUpdated_NonExistentList_ShouldFail()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var nonExistentListId = Guid.NewGuid();
        var eventId = Guid.NewGuid();

        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = nonExistentListId, // Non-existent list
            EventType = "TodoListUpdated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Updated Title",
                Description = "Updated Description"
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - No idempotency record (event failed)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_InvalidPayload_MissingRequiredFields_ShouldFail()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var eventId = Guid.NewGuid();
        var entityId = Guid.NewGuid();

        var todoList = TodoList.Create("Payload Test List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        // Payload missing required 'Title' field
        var clientEvent = new ClientTodoEvent
        {
            EventId = eventId,
            EntityId = entityId,
            EventType = "TodoItemCreated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = DateTimeOffset.UtcNow,
            Payload = JsonSerializer.Serialize(new
            {
                // Missing Title!
                Description = "Description without title",
                Priority = TodoPriority.Medium,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Item should NOT be created (null title)
        var createdItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstOrDefaultAsync(x => x.Id == entityId);
        createdItem.Should().BeNull();

        // No idempotency record (event failed)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == eventId);
        processed.Should().BeNull();
    }

    #endregion

    #region Conflict Resolution Tests

    [Fact]
    public async Task ProcessClientEvent_TodoListUpdated_LastWriteWins_OlderTimestamp_ShouldBeIgnored()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        // Create existing list (server version)
        var todoList = TodoList.Create("Server Title", "Server Description", "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        // Detach to get fresh data
        context.Entry(todoList).State = EntityState.Detached;
        var existingList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoList.Id);
        var serverUpdatedAt = existingList.UpdatedAt ?? existingList.CreatedAt;

        // Client event with OLDER timestamp (should be ignored)
        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = todoList.Id,
            EventType = "TodoListUpdated",
            UserId = "test-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = serverUpdatedAt.AddMinutes(-10), // 10 minutes BEFORE server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Old Client Title",
                Description = "Old Client Description"
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Server version should be preserved
        context.Entry(existingList).State = EntityState.Detached;
        var afterUpdate = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == todoList.Id);

        afterUpdate.Title.Should().Be("Server Title"); // Unchanged
        afterUpdate.Description.Should().Be("Server Description"); // Unchanged

        // Idempotency record should still be created (event was handled, just ignored due to timestamp)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoListCreated_AlreadyExists_ShouldApplyLastWriteWins()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var listId = Guid.NewGuid();

        // Create existing list with specific ID (simulating server-side creation)
        var existingList = TodoList.Create("Server Created List", "Server Description", "server-user");
        SetEntityId(existingList, listId);
        SetEntityTenantId(existingList, tenant.Id);
        context.TodoLists.Add(existingList);
        await context.SaveChangesAsync();

        context.Entry(existingList).State = EntityState.Detached;
        var serverList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == listId);
        var serverUpdatedAt = serverList.UpdatedAt ?? serverList.CreatedAt;

        // Client sends TodoListCreated with NEWER timestamp (same ID - conflict)
        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = listId, // Same ID as existing
            EventType = "TodoListCreated",
            UserId = "client-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = serverUpdatedAt.AddMinutes(5), // NEWER than server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Client Created List",
                Description = "Client Description"
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Client version should be applied (newer timestamp wins)
        context.Entry(serverList).State = EntityState.Detached;
        var afterConflict = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == listId);

        afterConflict.Title.Should().Be("Client Created List"); // Updated to client version
        afterConflict.Description.Should().Be("Client Description"); // Updated to client version

        // Idempotency record should be created
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoListCreated_AlreadyExists_OlderTimestamp_ShouldBeIgnored()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();
        var listId = Guid.NewGuid();

        // Create existing list
        var existingList = TodoList.Create("Existing List", "Existing Description", "server-user");
        SetEntityId(existingList, listId);
        SetEntityTenantId(existingList, tenant.Id);
        context.TodoLists.Add(existingList);
        await context.SaveChangesAsync();

        context.Entry(existingList).State = EntityState.Detached;
        var serverList = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == listId);
        var serverUpdatedAt = serverList.UpdatedAt ?? serverList.CreatedAt;

        // Client sends TodoListCreated with OLDER timestamp (should be ignored)
        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = listId,
            EventType = "TodoListCreated",
            UserId = "client-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = serverUpdatedAt.AddMinutes(-5), // OLDER than server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Older Client List",
                Description = "Older Client Description"
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Server version should be preserved
        context.Entry(serverList).State = EntityState.Detached;
        var afterConflict = await context.TodoLists
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == listId);

        afterConflict.Title.Should().Be("Existing List"); // Unchanged
        afterConflict.Description.Should().Be("Existing Description"); // Unchanged

        // Idempotency record should be created (event was handled)
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
    }

    [Fact]
    public async Task ProcessClientEvent_TodoItemCreated_AlreadyExists_ShouldApplyLastWriteWins()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var processor = new ClientEventProcessor(
            context,
            NullLogger<ClientEventProcessor>.Instance);

        var tenant = await context.Tenants.FirstAsync();

        var todoList = TodoList.Create("Conflict Item List", null, "test-user");
        SetEntityTenantId(todoList, tenant.Id);
        context.TodoLists.Add(todoList);
        await context.SaveChangesAsync();

        // Create existing item with specific ID
        var itemId = Guid.NewGuid();
        var existingItem = TodoItem.Create("Server Item", "Server Description", null, TodoPriority.Low, todoList.Id);
        SetEntityId(existingItem, itemId);
        SetEntityTenantId(existingItem, tenant.Id);
        context.TodoItems.Add(existingItem);
        await context.SaveChangesAsync();

        context.Entry(existingItem).State = EntityState.Detached;
        var serverItem = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == itemId);
        var serverUpdatedAt = serverItem.UpdatedAt ?? serverItem.CreatedAt;

        // Client sends TodoItemCreated with NEWER timestamp (same ID - conflict)
        var clientEvent = new ClientTodoEvent
        {
            EventId = Guid.NewGuid(),
            EntityId = itemId, // Same ID as existing
            EventType = "TodoItemCreated",
            UserId = "client-user",
            TenantId = tenant.Id,
            ClientId = Guid.NewGuid(),
            LocalSequence = 1,
            ClientTimestamp = serverUpdatedAt.AddMinutes(5), // NEWER than server
            Payload = JsonSerializer.Serialize(new
            {
                Title = "Client Item",
                Description = "Client Description",
                Priority = TodoPriority.Critical,
                TodoListId = todoList.Id,
                IsCompleted = false
            }, JsonOptions)
        };

        var messageJson = JsonSerializer.Serialize(clientEvent, JsonOptions);

        // Act
        await processor.ProcessAsync(messageJson, CancellationToken.None);

        // Assert - Client version should be applied
        context.Entry(serverItem).State = EntityState.Detached;
        var afterConflict = await context.TodoItems
            .IgnoreQueryFilters()
            .FirstAsync(x => x.Id == itemId);

        afterConflict.Title.Should().Be("Client Item");
        afterConflict.Description.Should().Be("Client Description");
        afterConflict.Priority.Should().Be(TodoPriority.Critical);

        // Idempotency record should be created
        var processed = await context.ProcessedClientEvents
            .FirstOrDefaultAsync(x => x.EventId == clientEvent.EventId);
        processed.Should().NotBeNull();
    }

    #endregion

    private static void SetEntityId(object entity, Guid id)
    {
        var property = entity.GetType().GetProperty("Id");
        property?.SetValue(entity, id);
    }

    private static void SetEntityTenantId(object entity, Guid tenantId)
    {
        var property = entity.GetType().GetProperty("TenantId");
        property?.SetValue(entity, tenantId);
    }
}
