using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using FCA_MauiApp.Models.Enums;
using FCA_MauiApp.Models.Events;
using FCA_MauiApp.Services.Outbox;
using FCA_MauiApp.Services.Session;
using Microsoft.EntityFrameworkCore;
using Serilog;

namespace FCA_MauiApp.Services.Todo;

/// <summary>
/// Service for managing todo lists and items with outbox pattern support.
/// </summary>
public class TodoService : ITodoService
{
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly IOutboxService _outboxService;
    private readonly ISessionService _sessionService;

    public TodoService(
        IDbContextFactory<AppDbContext> dbContextFactory,
        IOutboxService outboxService,
        ISessionService sessionService)
    {
        _dbContextFactory = dbContextFactory;
        _outboxService = outboxService;
        _sessionService = sessionService;
    }

    private (Guid TenantId, string UserId) GetCurrentContext()
    {
        var session = _sessionService.CurrentSession;
        if (session?.Tenant == null)
        {
            throw new InvalidOperationException("No active session with tenant.");
        }
        return (session.Tenant.TenantId, session.UserId);
    }

    #region TodoList Operations

    public async Task<TodoList> CreateTodoListAsync(string title, string? description = null)
    {
        var (tenantId, userId) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoList = new TodoList
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                UserId = userId,
                Title = title,
                Description = description,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            db.TodoLists.Add(todoList);

            await _outboxService.AddEventAsync(db, todoList.Id, ClientEventTypes.TodoListCreated,
                new TodoListPayload { Title = title, Description = description });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Created TodoList {Id}: {Title}", todoList.Id, title);
            return todoList;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TodoList> UpdateTodoListAsync(Guid id, string title, string? description = null)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoList = await db.TodoLists
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);

            if (todoList == null)
            {
                throw new InvalidOperationException($"TodoList {id} not found.");
            }

            todoList.Title = title;
            todoList.Description = description;
            todoList.UpdatedAt = DateTime.UtcNow;

            await _outboxService.AddEventAsync(db, todoList.Id, ClientEventTypes.TodoListUpdated,
                new TodoListPayload { Title = title, Description = description });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Updated TodoList {Id}: {Title}", todoList.Id, title);
            return todoList;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteTodoListAsync(Guid id)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoList = await db.TodoLists
                .Include(t => t.Items)
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);

            if (todoList == null)
            {
                throw new InvalidOperationException($"TodoList {id} not found.");
            }

            var now = DateTime.UtcNow;
            todoList.IsDeleted = true;
            todoList.DeletedAt = now;

            // Soft-delete all items
            foreach (var item in todoList.Items.Where(i => !i.IsDeleted))
            {
                item.IsDeleted = true;
                item.DeletedAt = now;
            }

            await _outboxService.AddEventAsync(db, todoList.Id, ClientEventTypes.TodoListDeleted,
                new TodoListPayload { Title = todoList.Title, Description = todoList.Description });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Deleted TodoList {Id}", id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TodoList?> GetTodoListAsync(Guid id)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        return await db.TodoLists
            .Include(t => t.Items.Where(i => !i.IsDeleted))
            .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);
    }

    public async Task<List<TodoList>> GetTodoListsAsync()
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        return await db.TodoLists
            .Include(t => t.Items.Where(i => !i.IsDeleted))
            .Where(t => t.TenantId == tenantId && !t.IsDeleted)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync();
    }

    #endregion

    #region TodoItem Operations

    public async Task<TodoItem> CreateTodoItemAsync(
        Guid todoListId,
        string title,
        string? description = null,
        DateTime? dueDate = null,
        TodoPriority priority = TodoPriority.None)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            // Verify the list exists and belongs to tenant
            var listExists = await db.TodoLists
                .AnyAsync(t => t.Id == todoListId && t.TenantId == tenantId && !t.IsDeleted);

            if (!listExists)
            {
                throw new InvalidOperationException($"TodoList {todoListId} not found.");
            }

            var todoItem = new TodoItem
            {
                Id = Guid.NewGuid(),
                TodoListId = todoListId,
                TenantId = tenantId,
                Title = title,
                Description = description,
                DueDate = dueDate,
                Priority = priority,
                IsCompleted = false,
                CreatedAt = DateTime.UtcNow,
                IsDeleted = false
            };

            db.TodoItems.Add(todoItem);

            await _outboxService.AddEventAsync(db, todoItem.Id, ClientEventTypes.TodoItemCreated,
                new TodoItemPayload
                {
                    Title = title,
                    Description = description,
                    DueDate = dueDate,
                    Priority = priority.ToString(),
                    TodoListId = todoListId,
                    IsCompleted = false
                });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Created TodoItem {Id}: {Title} in list {ListId}", todoItem.Id, title, todoListId);
            return todoItem;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TodoItem> UpdateTodoItemAsync(
        Guid id,
        string title,
        string? description = null,
        DateTime? dueDate = null,
        TodoPriority priority = TodoPriority.None)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoItem = await db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);

            if (todoItem == null)
            {
                throw new InvalidOperationException($"TodoItem {id} not found.");
            }

            todoItem.Title = title;
            todoItem.Description = description;
            todoItem.DueDate = dueDate;
            todoItem.Priority = priority;
            todoItem.UpdatedAt = DateTime.UtcNow;

            await _outboxService.AddEventAsync(db, todoItem.Id, ClientEventTypes.TodoItemUpdated,
                new TodoItemPayload
                {
                    Title = title,
                    Description = description,
                    DueDate = dueDate,
                    Priority = priority.ToString(),
                    TodoListId = todoItem.TodoListId,
                    IsCompleted = todoItem.IsCompleted
                });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Updated TodoItem {Id}: {Title}", todoItem.Id, title);
            return todoItem;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TodoItem> CompleteTodoItemAsync(Guid id)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoItem = await db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);

            if (todoItem == null)
            {
                throw new InvalidOperationException($"TodoItem {id} not found.");
            }

            todoItem.IsCompleted = true;
            todoItem.CompletedAt = DateTime.UtcNow;
            todoItem.UpdatedAt = DateTime.UtcNow;

            await _outboxService.AddEventAsync(db, todoItem.Id, ClientEventTypes.TodoItemCompleted,
                new TodoItemPayload
                {
                    Title = todoItem.Title,
                    Description = todoItem.Description,
                    DueDate = todoItem.DueDate,
                    Priority = todoItem.Priority.ToString(),
                    TodoListId = todoItem.TodoListId,
                    IsCompleted = true
                });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Completed TodoItem {Id}", id);
            return todoItem;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TodoItem> UncompleteTodoItemAsync(Guid id)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoItem = await db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);

            if (todoItem == null)
            {
                throw new InvalidOperationException($"TodoItem {id} not found.");
            }

            todoItem.IsCompleted = false;
            todoItem.CompletedAt = null;
            todoItem.UpdatedAt = DateTime.UtcNow;

            // Emit as update event since uncomplete is a state change
            await _outboxService.AddEventAsync(db, todoItem.Id, ClientEventTypes.TodoItemUpdated,
                new TodoItemPayload
                {
                    Title = todoItem.Title,
                    Description = todoItem.Description,
                    DueDate = todoItem.DueDate,
                    Priority = todoItem.Priority.ToString(),
                    TodoListId = todoItem.TodoListId,
                    IsCompleted = false
                });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Uncompleted TodoItem {Id}", id);
            return todoItem;
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task DeleteTodoItemAsync(Guid id)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        await using var transaction = await db.Database.BeginTransactionAsync();

        try
        {
            var todoItem = await db.TodoItems
                .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);

            if (todoItem == null)
            {
                throw new InvalidOperationException($"TodoItem {id} not found.");
            }

            todoItem.IsDeleted = true;
            todoItem.DeletedAt = DateTime.UtcNow;

            await _outboxService.AddEventAsync(db, todoItem.Id, ClientEventTypes.TodoItemDeleted,
                new TodoItemPayload
                {
                    Title = todoItem.Title,
                    Description = todoItem.Description,
                    DueDate = todoItem.DueDate,
                    Priority = todoItem.Priority.ToString(),
                    TodoListId = todoItem.TodoListId,
                    IsCompleted = todoItem.IsCompleted
                });

            await db.SaveChangesAsync();
            await transaction.CommitAsync();

            Log.Information("Deleted TodoItem {Id}", id);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<TodoItem?> GetTodoItemAsync(Guid id)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        return await db.TodoItems
            .Include(t => t.TodoList)
            .FirstOrDefaultAsync(t => t.Id == id && t.TenantId == tenantId && !t.IsDeleted);
    }

    public async Task<List<TodoItem>> GetTodoItemsAsync(Guid todoListId)
    {
        var (tenantId, _) = GetCurrentContext();

        await using var db = await _dbContextFactory.CreateDbContextAsync();
        return await db.TodoItems
            .Where(t => t.TodoListId == todoListId && t.TenantId == tenantId && !t.IsDeleted)
            .OrderBy(t => t.IsCompleted)
            .ThenByDescending(t => t.Priority)
            .ThenBy(t => t.DueDate)
            .ThenBy(t => t.CreatedAt)
            .ToListAsync();
    }

    #endregion
}
