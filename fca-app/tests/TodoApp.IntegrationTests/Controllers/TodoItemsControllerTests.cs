using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using TodoApp.IntegrationTests.Fixtures;
using TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;
using TodoApp.Application.Features.TodoItems.Commands.UpdateTodoItem;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItemById;
using TodoApp.Application.Features.TodoItems.Queries.GetTodoItems;
using TodoApp.Domain.Enums;
using TodoApp.IntegrationTests.Fixtures;

namespace TodoApp.IntegrationTests.Controllers;

public class TodoItemsControllerTests : IntegrationTestBase
{
    public TodoItemsControllerTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    #region GET /api/v1/todoitems Tests

    [Fact]
    public async Task GetAll_WithTodoListId_ShouldReturnItems()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        await TestDataHelper.CreateTodoItemAsync(client, listId, "Task 1");
        await TestDataHelper.CreateTodoItemAsync(client, listId, "Task 2");

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems?todoListId={listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoItemDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(2);
    }

    [Fact]
    public async Task GetAll_FilterByCompleted_ShouldFilter()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId1 = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task 1");
        await TestDataHelper.CreateTodoItemAsync(client, listId, "Task 2");

        // Complete one item
        await client.PatchAsync($"/api/v1/todoitems/{itemId1}/complete", null);

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems?todoListId={listId}&isCompleted=true");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoItemDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(1);
        result.Items.First().IsCompleted.Should().BeTrue();
    }

    [Fact]
    public async Task GetAll_FilterByPriority_ShouldFilter()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        await TestDataHelper.CreateTodoItemAsync(client, listId, "Low Task", priority: TodoPriority.Low);
        await TestDataHelper.CreateTodoItemAsync(client, listId, "High Task", priority: TodoPriority.High);
        await TestDataHelper.CreateTodoItemAsync(client, listId, "Critical Task", priority: TodoPriority.Critical);

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems?todoListId={listId}&priority=3"); // High = 3

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoItemDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(1);
        result.Items.First().Priority.Should().Be(TodoPriority.High);
    }

    [Fact]
    public async Task GetAll_WithPagination_ShouldWork()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        for (int i = 0; i < 5; i++)
        {
            await TestDataHelper.CreateTodoItemAsync(client, listId, $"Task {i}");
        }

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems?todoListId={listId}&page=1&pageSize=2");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoItemDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(5);
        result.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public async Task GetAll_WithoutAuth_ShouldReturn401()
    {
        // Act
        var response = await Client.GetAsync($"/api/v1/todoitems?todoListId={Guid.NewGuid()}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region GET /api/v1/todoitems/{id} Tests

    [Fact]
    public async Task GetById_WithValidId_ShouldReturnItem()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var title = Faker.Lorem.Sentence(3);
        var description = Faker.Lorem.Paragraph();
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, title, description, priority: TodoPriority.High);

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems/{itemId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<TodoItemDetailDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(itemId);
        result.Title.Should().Be(title);
        result.Description.Should().Be(description);
        result.Priority.Should().Be(TodoPriority.High);
        result.IsCompleted.Should().BeFalse();
        result.TodoListId.Should().Be(listId);
    }

    [Fact]
    public async Task GetById_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"/api/v1/todoitems/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region POST /api/v1/todoitems Tests

    [Fact]
    public async Task Create_WithValidData_ShouldReturn201()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");

        var title = Faker.Lorem.Sentence(3);
        var description = Faker.Lorem.Paragraph();
        var dueDate = DateTime.UtcNow.AddDays(7);
        var command = new CreateTodoItemCommand(
            listId,
            title,
            description,
            dueDate,
            TodoPriority.High);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todoitems", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();

        var result = await response.Content.ReadFromJsonAsync<CreateTodoItemResponse>();
        result.Should().NotBeNull();
        result!.Id.Should().NotBeEmpty();
        result.Title.Should().Be(title);
        result.Description.Should().Be(description);
        result.Priority.Should().Be(TodoPriority.High);
        result.IsCompleted.Should().BeFalse();
    }

    [Fact]
    public async Task Create_WithInvalidTodoListId_ShouldReturn422()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();

        var command = new CreateTodoItemCommand(
            Guid.NewGuid(), // Non-existent list
            Faker.Lorem.Sentence(3),
            null,
            null,
            TodoPriority.Medium);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todoitems", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithEmptyTitle_ShouldReturn400(string emptyTitle)
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");

        var command = new CreateTodoItemCommand(
            listId,
            emptyTitle,
            null,
            null,
            TodoPriority.Medium);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todoitems", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData(TodoPriority.Low)]
    [InlineData(TodoPriority.Medium)]
    [InlineData(TodoPriority.High)]
    [InlineData(TodoPriority.Critical)]
    public async Task Create_WithAllPriorities_ShouldWork(TodoPriority priority)
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");

        var command = new CreateTodoItemCommand(
            listId,
            $"Task with {priority} priority",
            null,
            null,
            priority);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todoitems", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);

        var createResult = await response.Content.ReadFromJsonAsync<CreateTodoItemResponse>();
        createResult!.Priority.Should().Be(priority);

        var getResponse = await client.GetAsync($"/api/v1/todoitems/{createResult.Id}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItemDetailDto>();
        result!.Priority.Should().Be(priority);
    }

    [Fact]
    public async Task Create_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        var command = new CreateTodoItemCommand(
            Guid.NewGuid(),
            "Task",
            null,
            null,
            TodoPriority.Medium);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todoitems", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region PUT /api/v1/todoitems/{id} Tests

    [Fact]
    public async Task Update_WithValidData_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Original Title");

        var command = new UpdateTodoItemCommand(
            itemId,
            "Updated Title",
            "Updated Description",
            DateTime.UtcNow.AddDays(14),
            TodoPriority.Critical);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todoitems/{itemId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify update
        var getResponse = await client.GetAsync($"/api/v1/todoitems/{itemId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItemDetailDto>();
        result!.Title.Should().Be("Updated Title");
        result.Description.Should().Be("Updated Description");
        result.Priority.Should().Be(TodoPriority.Critical);
    }

    [Fact]
    public async Task Update_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        var command = new UpdateTodoItemCommand(
            invalidId,
            "Updated Title",
            null,
            null,
            TodoPriority.Medium);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todoitems/{invalidId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_WithMismatchedId_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Original Title");

        var command = new UpdateTodoItemCommand(
            Guid.NewGuid(), // Different ID
            "Updated Title",
            null,
            null,
            TodoPriority.Medium);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todoitems/{itemId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region PATCH /api/v1/todoitems/{id}/complete Tests

    [Fact]
    public async Task Complete_WithValidId_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task to Complete");

        // Act
        var response = await client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify completion
        var getResponse = await client.GetAsync($"/api/v1/todoitems/{itemId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoItemDetailDto>();
        result!.IsCompleted.Should().BeTrue();
        result.CompletedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task Complete_AlreadyCompleted_ShouldStillReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task");

        // Complete first time
        await client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Act - Complete second time
        var response = await client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Complete_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        // Act
        var response = await client.PatchAsync($"/api/v1/todoitems/{invalidId}/complete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region PATCH /api/v1/todoitems/{id}/incomplete Tests

    [Fact]
    public async Task Incomplete_WithValidId_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task to Incomplete");

        // Complete the item first
        await client.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Verify it's completed
        var getResponse = await client.GetAsync($"/api/v1/todoitems/{itemId}");
        var completedItem = await getResponse.Content.ReadFromJsonAsync<TodoItemDetailDto>();
        completedItem!.IsCompleted.Should().BeTrue();

        // Act
        var response = await client.PatchAsync($"/api/v1/todoitems/{itemId}/incomplete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify incompletion
        var getResponse2 = await client.GetAsync($"/api/v1/todoitems/{itemId}");
        var result = await getResponse2.Content.ReadFromJsonAsync<TodoItemDetailDto>();
        result!.IsCompleted.Should().BeFalse();
        result.CompletedAt.Should().BeNull();
    }

    [Fact]
    public async Task Incomplete_AlreadyIncomplete_ShouldStillReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task");

        // Item is already incomplete by default

        // Act
        var response = await client.PatchAsync($"/api/v1/todoitems/{itemId}/incomplete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Incomplete_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        // Act
        var response = await client.PatchAsync($"/api/v1/todoitems/{invalidId}/incomplete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Incomplete_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        var authenticatedClient = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(authenticatedClient, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(authenticatedClient, listId, "Task");

        // Act
        var response = await Client.PatchAsync($"/api/v1/todoitems/{itemId}/incomplete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Incomplete_OtherUserItem_ShouldReturn404()
    {
        // Arrange
        var client1 = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client1, "User1 List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client1, listId, "User1 Task");

        // Complete the item first
        await client1.PatchAsync($"/api/v1/todoitems/{itemId}/complete", null);

        // Create another authenticated client (different user)
        var client2 = await CreateAuthenticatedClientAsync();

        // Act - Try to incomplete item as different user
        var response = await client2.PatchAsync($"/api/v1/todoitems/{itemId}/incomplete", null);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region DELETE /api/v1/todoitems/{id} Tests

    [Fact]
    public async Task Delete_WithValidId_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task to Delete");

        // Act
        var response = await client.DeleteAsync($"/api/v1/todoitems/{itemId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify deletion
        var getResponse = await client.GetAsync($"/api/v1/todoitems/{itemId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        // Act
        var response = await client.DeleteAsync($"/api/v1/todoitems/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_ShouldNotAffectOtherItems()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "My List");
        var itemId1 = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task 1");
        var itemId2 = await TestDataHelper.CreateTodoItemAsync(client, listId, "Task 2");

        // Act
        await client.DeleteAsync($"/api/v1/todoitems/{itemId1}");

        // Assert - other item still exists
        var getResponse = await client.GetAsync($"/api/v1/todoitems/{itemId2}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Delete_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        var authenticatedClient = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(authenticatedClient, "My List");
        var itemId = await TestDataHelper.CreateTodoItemAsync(authenticatedClient, listId, "Task");

        // Act
        var response = await Client.DeleteAsync($"/api/v1/todoitems/{itemId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion
}
