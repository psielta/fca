using FCA_MauiApp.ApiClient;
using FCA_MauiApp.Data;
using FCA_MauiApp.Models.Entities;
using FCA_MauiApp.Services.Session;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FCA_MauiApp.Services.Sync;

/// <summary>
/// Service responsible for initial synchronization of todos from REST API to local SQLite database.
/// Called after login to ensure local database has all data even if Kafka offsets were committed.
/// </summary>
public class TodoInitialSyncService : ITodoInitialSyncService
{
    private readonly IClient _apiClient;
    private readonly IDbContextFactory<AppDbContext> _dbContextFactory;
    private readonly ISessionService _sessionService;
    private readonly ILogger<TodoInitialSyncService> _logger;

    private const int PageSize = 100;

    public TodoInitialSyncService(
        IClient apiClient,
        IDbContextFactory<AppDbContext> dbContextFactory,
        ISessionService sessionService,
        ILogger<TodoInitialSyncService> logger)
    {
        _apiClient = apiClient;
        _dbContextFactory = dbContextFactory;
        _sessionService = sessionService;
        _logger = logger;
    }

    public async Task<SyncResult> SyncAllAsync(CancellationToken ct = default)
    {
        var session = _sessionService.CurrentSession;
        if (session?.Tenant == null)
        {
            _logger.LogWarning("Initial sync skipped: no active session or tenant");
            return new SyncResult(false, 0, 0, "No active session");
        }

        var tenantId = session.Tenant.TenantId;
        var userId = session.UserId;

        _logger.LogInformation("Starting initial sync for tenant {TenantId}, user {UserId}", tenantId, userId);

        try
        {
            await using var db = await _dbContextFactory.CreateDbContextAsync(ct);

            int totalLists = 0;
            int totalItems = 0;
            int page = 1;

            // Fetch all lists (paginated)
            while (true)
            {
                ct.ThrowIfCancellationRequested();

                var listsPage = await _apiClient.TodoListsGETAsync(page, PageSize, ct);
                if (listsPage?.Items == null || listsPage.Items.Count == 0)
                    break;

                foreach (var listDto in listsPage.Items)
                {
                    if (listDto.Id == null)
                        continue;

                    // Upsert TodoList
                    var existingList = await db.TodoLists.FindAsync([listDto.Id.Value], ct);
                    if (existingList == null)
                    {
                        var newList = MapToEntity(listDto, tenantId, userId);
                        db.TodoLists.Add(newList);
                        _logger.LogDebug("Adding new TodoList {Id}: {Title}", listDto.Id, listDto.Title);
                    }
                    else
                    {
                        UpdateEntity(existingList, listDto);
                        _logger.LogDebug("Updating existing TodoList {Id}: {Title}", listDto.Id, listDto.Title);
                    }
                    totalLists++;

                    // Fetch items for this list (paginated, using TodoItemsGETAsync for Description)
                    int itemPage = 1;
                    while (true)
                    {
                        ct.ThrowIfCancellationRequested();

                        var itemsPage = await _apiClient.TodoItemsGETAsync(
                            listDto.Id.Value, null, null, itemPage, PageSize, ct);

                        if (itemsPage?.Items == null || itemsPage.Items.Count == 0)
                            break;

                        foreach (var itemDto in itemsPage.Items)
                        {
                            if (itemDto.Id == null)
                                continue;

                            // Upsert TodoItem
                            var existingItem = await db.TodoItems.FindAsync([itemDto.Id.Value], ct);
                            if (existingItem == null)
                            {
                                var newItem = MapToEntity(itemDto, listDto.Id.Value, tenantId);
                                db.TodoItems.Add(newItem);
                                _logger.LogDebug("Adding new TodoItem {Id}: {Title}", itemDto.Id, itemDto.Title);
                            }
                            else
                            {
                                UpdateEntity(existingItem, itemDto);
                                _logger.LogDebug("Updating existing TodoItem {Id}: {Title}", itemDto.Id, itemDto.Title);
                            }
                            totalItems++;
                        }

                        if (itemsPage.HasNextPage != true)
                            break;
                        itemPage++;
                    }
                }

                if (listsPage.HasNextPage != true)
                    break;
                page++;
            }

            await db.SaveChangesAsync(ct);

            _logger.LogInformation(
                "Initial sync completed: {Lists} lists, {Items} items synced",
                totalLists, totalItems);

            return new SyncResult(true, totalLists, totalItems);
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Initial sync was cancelled");
            return new SyncResult(false, 0, 0, "Sync cancelled");
        }
        catch (ApiException ex)
        {
            _logger.LogError(ex, "API error during initial sync: {StatusCode}", ex.StatusCode);
            return new SyncResult(false, 0, 0, $"API error: {ex.Message}");
        }
        catch (HttpRequestException ex)
        {
            _logger.LogWarning(ex, "Network error during initial sync (offline?)");
            return new SyncResult(false, 0, 0, "Network error - device may be offline");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during initial sync");
            return new SyncResult(false, 0, 0, ex.Message);
        }
    }

    private static TodoList MapToEntity(TodoListDto dto, Guid tenantId, string userId)
    {
        return new TodoList
        {
            Id = dto.Id!.Value,
            TenantId = tenantId,
            UserId = userId,
            Title = dto.Title ?? string.Empty,
            Description = dto.Description,
            CreatedAt = dto.CreatedAt?.DateTime ?? DateTime.UtcNow,
            IsDeleted = false
        };
    }

    private static void UpdateEntity(TodoList entity, TodoListDto dto)
    {
        entity.Title = dto.Title ?? entity.Title;
        entity.Description = dto.Description;
        // Don't update CreatedAt on updates
        // Don't change IsDeleted - if it was deleted locally, keep it that way
    }

    private static TodoItem MapToEntity(TodoItemDto dto, Guid todoListId, Guid tenantId)
    {
        return new TodoItem
        {
            Id = dto.Id!.Value,
            TodoListId = todoListId,
            TenantId = tenantId,
            Title = dto.Title ?? string.Empty,
            Description = dto.Description,
            IsCompleted = dto.IsCompleted ?? false,
            DueDate = dto.DueDate?.DateTime,
            Priority = MapPriority(dto.Priority),
            CreatedAt = dto.CreatedAt?.DateTime ?? DateTime.UtcNow,
            CompletedAt = dto.CompletedAt?.DateTime,
            IsDeleted = false
        };
    }

    private static void UpdateEntity(TodoItem entity, TodoItemDto dto)
    {
        entity.Title = dto.Title ?? entity.Title;
        entity.Description = dto.Description;
        entity.IsCompleted = dto.IsCompleted ?? entity.IsCompleted;
        entity.DueDate = dto.DueDate?.DateTime;
        entity.Priority = MapPriority(dto.Priority);
        entity.CompletedAt = dto.CompletedAt?.DateTime;
        // Don't update CreatedAt on updates
        // Don't change IsDeleted - if it was deleted locally, keep it that way
    }

    private static Models.Enums.TodoPriority MapPriority(ApiClient.TodoPriority? apiPriority)
    {
        // API uses numeric enum: _0=0, _1=1, _2=2, _3=3
        // Local uses: None=0, Low=1, Medium=2, High=3, Critical=4
        return apiPriority switch
        {
            ApiClient.TodoPriority._0 => Models.Enums.TodoPriority.Low,
            ApiClient.TodoPriority._1 => Models.Enums.TodoPriority.Medium,
            ApiClient.TodoPriority._2 => Models.Enums.TodoPriority.High,
            ApiClient.TodoPriority._3 => Models.Enums.TodoPriority.Critical,
            _ => Models.Enums.TodoPriority.None
        };
    }
}
