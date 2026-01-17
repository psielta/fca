using System.Net.Http.Json;
using TodoApp.Application.Features.TodoItems.Commands.CreateTodoItem;
using TodoApp.Application.Features.TodoLists.Commands.CreateTodoList;
using TodoApp.Domain.Enums;

namespace TodoApp.IntegrationTests.Fixtures;

public static class TestDataHelper
{
    public static async Task<Guid> CreateTodoListAsync(HttpClient client, string title, string? description = null)
    {
        var command = new CreateTodoListCommand(title, description);

        var response = await client.PostAsJsonAsync("/api/v1/todolists", command);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CreateTodoListResponse>();
        return result!.Id;
    }

    public static async Task<Guid> CreateTodoItemAsync(
        HttpClient client,
        Guid todoListId,
        string title,
        string? description = null,
        DateTime? dueDate = null,
        TodoPriority priority = TodoPriority.Medium)
    {
        var command = new CreateTodoItemCommand(todoListId, title, description, dueDate, priority);

        var response = await client.PostAsJsonAsync("/api/v1/todoitems", command);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<CreateTodoItemResponse>();
        return result!.Id;
    }
}
