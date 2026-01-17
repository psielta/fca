using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using TodoApp.IntegrationTests.Fixtures;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.Application.Features.TodoLists.Commands.UpdateTodoList;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoListById;
using TodoApp.Application.Features.TodoLists.Queries.GetTodoLists;
using TodoApp.IntegrationTests.Fixtures;

namespace TodoApp.IntegrationTests.Controllers;

public class TodoListsControllerTests : IntegrationTestBase
{
    public TodoListsControllerTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    #region GET /api/v1/todolists Tests

    [Fact]
    public async Task GetAll_WithAuth_ShouldReturnPaginatedList()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        await TestDataHelper.CreateTodoListAsync(client, Faker.Lorem.Sentence(3));
        await TestDataHelper.CreateTodoListAsync(client, Faker.Lorem.Sentence(3));

        // Act
        var response = await client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoListDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCountGreaterThanOrEqualTo(2);
        result.PageNumber.Should().Be(1);
    }

    [Fact]
    public async Task GetAll_WithPagination_ShouldRespectPageSize()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        for (int i = 0; i < 5; i++)
        {
            await TestDataHelper.CreateTodoListAsync(client, $"List {i}");
        }

        // Act
        var response = await client.GetAsync("/api/v1/todolists?page=1&pageSize=2");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoListDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().HaveCount(2);
        result.PageNumber.Should().Be(1);
        result.HasNextPage.Should().BeTrue();
    }

    [Fact]
    public async Task GetAll_WithoutAuth_ShouldReturn401()
    {
        // Act
        var response = await Client.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GetAll_ShouldOnlyReturnUserOwnLists()
    {
        // Arrange
        var client1 = await CreateAuthenticatedClientAsync();
        var client2 = await CreateAuthenticatedClientAsync();

        await TestDataHelper.CreateTodoListAsync(client1, "User1 List");
        await TestDataHelper.CreateTodoListAsync(client2, "User2 List");

        // Act
        var response = await client1.GetAsync("/api/v1/todolists");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<PaginatedListResponse<TodoListDto>>();
        result.Should().NotBeNull();
        result!.Items.Should().OnlyContain(x => x.Title == "User1 List");
    }

    #endregion

    #region GET /api/v1/todolists/{id} Tests

    [Fact]
    public async Task GetById_WithValidId_ShouldReturnList()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var title = Faker.Lorem.Sentence(3);
        var description = Faker.Lorem.Paragraph();
        var listId = await TestDataHelper.CreateTodoListAsync(client, title, description);

        // Act
        var response = await client.GetAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.Content.ReadFromJsonAsync<TodoListDetailDto>();
        result.Should().NotBeNull();
        result!.Id.Should().Be(listId);
        result.Title.Should().Be(title);
        result.Description.Should().Be(description);
        result.Items.Should().BeEmpty();
    }

    [Fact]
    public async Task GetById_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        // Act
        var response = await client.GetAsync($"/api/v1/todolists/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetById_FromOtherUser_ShouldReturn404()
    {
        // Arrange
        var client1 = await CreateAuthenticatedClientAsync();
        var client2 = await CreateAuthenticatedClientAsync();

        var listId = await TestDataHelper.CreateTodoListAsync(client1, "User1 List");

        // Act
        var response = await client2.GetAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    #endregion

    #region POST /api/v1/todolists Tests

    [Fact]
    public async Task Create_WithValidData_ShouldReturn201()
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
        response.Headers.Location.Should().NotBeNull();

        var result = await response.Content.ReadFromJsonAsync<CreateTodoListResponse>();
        result.Should().NotBeNull();
        result!.Id.Should().NotBeEmpty();
        result.Title.Should().Be(title);
        result.Description.Should().Be(description);
    }

    [Fact]
    public async Task Create_WithNullDescription_ShouldReturn201()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var command = new CreateTodoListCommand(
            Faker.Lorem.Sentence(3),
            null);

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_WithEmptyTitle_ShouldReturn400(string emptyTitle)
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var command = new CreateTodoListCommand(
            emptyTitle,
            Faker.Lorem.Paragraph());

        // Act
        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Create_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        var command = new CreateTodoListCommand(
            Faker.Lorem.Sentence(3),
            null);

        // Act
        var response = await Client.PostAsJsonAsync("/api/v1/todolists", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion

    #region PUT /api/v1/todolists/{id} Tests

    [Fact]
    public async Task Update_WithValidData_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Original Title");

        var command = new UpdateTodoListCommand(
            listId,
            "Updated Title",
            "Updated Description");

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todolists/{listId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify update
        var getResponse = await client.GetAsync($"/api/v1/todolists/{listId}");
        var result = await getResponse.Content.ReadFromJsonAsync<TodoListDetailDto>();
        result!.Title.Should().Be("Updated Title");
        result.Description.Should().Be("Updated Description");
    }

    [Fact]
    public async Task Update_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        var command = new UpdateTodoListCommand(
            invalidId,
            "Updated Title",
            null);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todolists/{invalidId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Update_WithMismatchedId_ShouldReturn400()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Original Title");

        var command = new UpdateTodoListCommand(
            Guid.NewGuid(), // Different ID
            "Updated Title",
            null);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todolists/{listId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Update_WithEmptyTitle_ShouldReturn400(string emptyTitle)
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "Original Title");

        var command = new UpdateTodoListCommand(
            listId,
            emptyTitle,
            null);

        // Act
        var response = await client.PutAsJsonAsync($"/api/v1/todolists/{listId}", command);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    #endregion

    #region DELETE /api/v1/todolists/{id} Tests

    [Fact]
    public async Task Delete_WithValidId_ShouldReturn204()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(client, "List to Delete");

        // Act
        var response = await client.DeleteAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // Verify deletion
        var getResponse = await client.GetAsync($"/api/v1/todolists/{listId}");
        getResponse.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_WithInvalidId_ShouldReturn404()
    {
        // Arrange
        var client = await CreateAuthenticatedClientAsync();
        var invalidId = Guid.NewGuid();

        // Act
        var response = await client.DeleteAsync($"/api/v1/todolists/{invalidId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_FromOtherUser_ShouldReturn404()
    {
        // Arrange
        var client1 = await CreateAuthenticatedClientAsync();
        var client2 = await CreateAuthenticatedClientAsync();

        var listId = await TestDataHelper.CreateTodoListAsync(client1, "User1 List");

        // Act
        var response = await client2.DeleteAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_WithoutAuth_ShouldReturn401()
    {
        // Arrange
        var authenticatedClient = await CreateAuthenticatedClientAsync();
        var listId = await TestDataHelper.CreateTodoListAsync(authenticatedClient, "List");

        // Act
        var response = await Client.DeleteAsync($"/api/v1/todolists/{listId}");

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    #endregion
}
