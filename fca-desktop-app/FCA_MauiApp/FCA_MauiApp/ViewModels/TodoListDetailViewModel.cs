using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FCA_MauiApp.Models.Enums;
using FCA_MauiApp.Services.Todo;
using Serilog;

namespace FCA_MauiApp.ViewModels;

/// <summary>
/// Display model for TodoItem in the UI.
/// </summary>
public partial class TodoItemDisplayModel : ObservableObject
{
    [ObservableProperty]
    private Guid _id;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string? _description;

    [ObservableProperty]
    private bool _isCompleted;

    [ObservableProperty]
    private DateTime? _dueDate;

    [ObservableProperty]
    private TodoPriority _priority;

    [ObservableProperty]
    private bool _isOverdue;
}

/// <summary>
/// ViewModel for the TodoListDetailPage.
/// </summary>
[QueryProperty(nameof(ListIdString), "listId")]
public partial class TodoListDetailViewModel : ObservableObject
{
    private readonly ITodoService _todoService;
    private readonly AdminLayoutViewModel _adminLayoutViewModel;

    public AdminLayoutViewModel AdminLayoutViewModel => _adminLayoutViewModel;

    private Guid _listId;
    public Guid ListId
    {
        get => _listId;
        set
        {
            if (SetProperty(ref _listId, value) && value != Guid.Empty)
            {
                _ = LoadDataAsync();
            }
        }
    }

    // Query parameter comes as string, convert to Guid
    public string ListIdString
    {
        set
        {
            if (Guid.TryParse(value, out var guid))
            {
                ListId = guid;
            }
        }
    }

    [ObservableProperty]
    private string _listTitle = string.Empty;

    [ObservableProperty]
    private string? _listDescription;

    [ObservableProperty]
    private ObservableCollection<TodoItemDisplayModel> _todoItems = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _sortBy = "priority";

    // Create Item Form
    [ObservableProperty]
    private bool _isCreateFormVisible;

    [ObservableProperty]
    private string _newItemTitle = string.Empty;

    [ObservableProperty]
    private string? _newItemDescription;

    [ObservableProperty]
    private DateTime? _newItemDueDate;

    [ObservableProperty]
    private TodoPriority _newItemPriority = TodoPriority.None;

    [ObservableProperty]
    private bool _isCreating;

    // Edit Item Form
    [ObservableProperty]
    private bool _isEditFormVisible;

    [ObservableProperty]
    private Guid _editingItemId;

    [ObservableProperty]
    private string _editItemTitle = string.Empty;

    [ObservableProperty]
    private string? _editItemDescription;

    [ObservableProperty]
    private DateTime? _editItemDueDate;

    [ObservableProperty]
    private TodoPriority _editItemPriority = TodoPriority.None;

    [ObservableProperty]
    private bool _isEditing;

    public List<TodoPriority> PriorityOptions { get; } = Enum.GetValues<TodoPriority>().ToList();

    public TodoListDetailViewModel(ITodoService todoService, AdminLayoutViewModel adminLayoutViewModel)
    {
        _todoService = todoService;
        _adminLayoutViewModel = adminLayoutViewModel;
    }

    [RelayCommand]
    private async Task LoadDataAsync()
    {
        if (IsLoading || ListId == Guid.Empty) return;

        try
        {
            IsLoading = true;
            HasError = false;
            ErrorMessage = string.Empty;

            var list = await _todoService.GetTodoListAsync(ListId);
            if (list == null)
            {
                HasError = true;
                ErrorMessage = "Todo list not found.";
                return;
            }

            ListTitle = list.Title;
            ListDescription = list.Description;

            var items = await _todoService.GetTodoItemsAsync(ListId);
            TodoItems.Clear();

            var sortedItems = SortItems(items.Select(item => new TodoItemDisplayModel
            {
                Id = item.Id,
                Title = item.Title,
                Description = item.Description,
                IsCompleted = item.IsCompleted,
                DueDate = item.DueDate,
                Priority = item.Priority,
                IsOverdue = item.DueDate.HasValue && item.DueDate.Value < DateTime.Today && !item.IsCompleted
            }));

            foreach (var item in sortedItems)
            {
                TodoItems.Add(item);
            }

            IsEmpty = TodoItems.Count == 0;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to load todo list detail");
            HasError = true;
            ErrorMessage = "Failed to load todo items. Please try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    private IEnumerable<TodoItemDisplayModel> SortItems(IEnumerable<TodoItemDisplayModel> items)
    {
        return SortBy switch
        {
            "priority" => items.OrderByDescending(i => i.Priority).ThenBy(i => i.IsCompleted),
            "dueDate" => items.OrderBy(i => i.DueDate ?? DateTime.MaxValue).ThenBy(i => i.IsCompleted),
            "title" => items.OrderBy(i => i.Title).ThenBy(i => i.IsCompleted),
            _ => items.OrderByDescending(i => i.Priority)
        };
    }

    [RelayCommand]
    private async Task ToggleCompleteAsync(TodoItemDisplayModel item)
    {
        try
        {
            // Toggle locally first for instant feedback
            var newState = !item.IsCompleted;
            item.IsCompleted = newState;
            item.IsOverdue = item.DueDate.HasValue && item.DueDate.Value < DateTime.Today && !newState;

            // Then persist to database
            if (newState)
            {
                await _todoService.CompleteTodoItemAsync(item.Id);
            }
            else
            {
                await _todoService.UncompleteTodoItemAsync(item.Id);
            }
        }
        catch (Exception ex)
        {
            // Revert on error
            item.IsCompleted = !item.IsCompleted;
            Log.Error(ex, "Failed to toggle todo item completion");
            HasError = true;
            ErrorMessage = "Failed to update item. Please try again.";
        }
    }

    [RelayCommand]
    private void ShowCreateForm()
    {
        NewItemTitle = string.Empty;
        NewItemDescription = null;
        NewItemDueDate = null;
        NewItemPriority = TodoPriority.None;
        IsCreateFormVisible = true;
    }

    [RelayCommand]
    private void HideCreateForm()
    {
        IsCreateFormVisible = false;
        NewItemTitle = string.Empty;
        NewItemDescription = null;
        NewItemDueDate = null;
        NewItemPriority = TodoPriority.None;
    }

    [RelayCommand]
    private async Task CreateItemAsync()
    {
        if (string.IsNullOrWhiteSpace(NewItemTitle)) return;
        if (IsCreating) return;

        try
        {
            IsCreating = true;
            await _todoService.CreateTodoItemAsync(
                ListId,
                NewItemTitle.Trim(),
                NewItemDescription?.Trim(),
                NewItemDueDate,
                NewItemPriority);
            HideCreateForm();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to create todo item");
            HasError = true;
            ErrorMessage = "Failed to create item. Please try again.";
        }
        finally
        {
            IsCreating = false;
        }
    }

    [RelayCommand]
    private void ShowEditForm(TodoItemDisplayModel item)
    {
        EditingItemId = item.Id;
        EditItemTitle = item.Title;
        EditItemDescription = item.Description;
        EditItemDueDate = item.DueDate;
        EditItemPriority = item.Priority;
        IsEditFormVisible = true;
    }

    [RelayCommand]
    private void HideEditForm()
    {
        IsEditFormVisible = false;
        EditingItemId = Guid.Empty;
        EditItemTitle = string.Empty;
        EditItemDescription = null;
        EditItemDueDate = null;
        EditItemPriority = TodoPriority.None;
    }

    [RelayCommand]
    private async Task UpdateItemAsync()
    {
        if (string.IsNullOrWhiteSpace(EditItemTitle)) return;
        if (IsEditing) return;

        try
        {
            IsEditing = true;
            await _todoService.UpdateTodoItemAsync(
                EditingItemId,
                EditItemTitle.Trim(),
                EditItemDescription?.Trim(),
                EditItemDueDate,
                EditItemPriority);
            HideEditForm();
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to update todo item");
            HasError = true;
            ErrorMessage = "Failed to update item. Please try again.";
        }
        finally
        {
            IsEditing = false;
        }
    }

    [RelayCommand]
    private async Task DeleteItemAsync(TodoItemDisplayModel item)
    {
        try
        {
            await _todoService.DeleteTodoItemAsync(item.Id);
            await LoadDataAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to delete todo item");
            HasError = true;
            ErrorMessage = "Failed to delete item. Please try again.";
        }
    }

    [RelayCommand]
    private async Task ChangeSortAsync(string sortOption)
    {
        SortBy = sortOption;
        await LoadDataAsync();
    }

    [RelayCommand]
    private async Task GoBackAsync()
    {
        try
        {
            // Navigate back in the stack (pop the current page)
            await Shell.Current.GoToAsync("..");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to navigate back");
        }
    }

    public void RefreshData()
    {
        _ = LoadDataAsync();
        AdminLayoutViewModel.RefreshUserInfo();
    }
}
