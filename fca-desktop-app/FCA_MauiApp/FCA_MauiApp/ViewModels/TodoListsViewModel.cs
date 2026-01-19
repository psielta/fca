using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FCA_MauiApp.Services.Todo;
using Serilog;

namespace FCA_MauiApp.ViewModels;

/// <summary>
/// Display model for TodoList items in the UI.
/// </summary>
public partial class TodoListDisplayModel : ObservableObject
{
    [ObservableProperty]
    private Guid _id;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string? _description;

    [ObservableProperty]
    private int _totalItems;

    [ObservableProperty]
    private int _completedItems;

    [ObservableProperty]
    private DateTime _createdAt;
}

/// <summary>
/// ViewModel for the TodoListsPage.
/// </summary>
public partial class TodoListsViewModel : ObservableObject
{
    private readonly ITodoService _todoService;
    private readonly AdminLayoutViewModel _adminLayoutViewModel;

    public AdminLayoutViewModel AdminLayoutViewModel => _adminLayoutViewModel;

    [ObservableProperty]
    private ObservableCollection<TodoListDisplayModel> _todoLists = new();

    [ObservableProperty]
    private bool _isLoading;

    [ObservableProperty]
    private bool _isEmpty;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    // Create Form
    [ObservableProperty]
    private bool _isCreateFormVisible;

    [ObservableProperty]
    private string _newListTitle = string.Empty;

    [ObservableProperty]
    private string? _newListDescription;

    [ObservableProperty]
    private bool _isCreating;

    // Edit Form
    [ObservableProperty]
    private bool _isEditFormVisible;

    [ObservableProperty]
    private Guid _editingListId;

    [ObservableProperty]
    private string _editListTitle = string.Empty;

    [ObservableProperty]
    private string? _editListDescription;

    [ObservableProperty]
    private bool _isEditing;

    public TodoListsViewModel(ITodoService todoService, AdminLayoutViewModel adminLayoutViewModel)
    {
        _todoService = todoService;
        _adminLayoutViewModel = adminLayoutViewModel;
    }

    [RelayCommand]
    private async Task LoadTodoListsAsync()
    {
        if (IsLoading) return;

        try
        {
            IsLoading = true;
            HasError = false;
            ErrorMessage = string.Empty;

            var lists = await _todoService.GetTodoListsAsync();
            TodoLists.Clear();

            foreach (var list in lists.OrderByDescending(l => l.CreatedAt))
            {
                var items = await _todoService.GetTodoItemsAsync(list.Id);
                TodoLists.Add(new TodoListDisplayModel
                {
                    Id = list.Id,
                    Title = list.Title,
                    Description = list.Description,
                    TotalItems = items.Count,
                    CompletedItems = items.Count(i => i.IsCompleted),
                    CreatedAt = list.CreatedAt
                });
            }

            IsEmpty = TodoLists.Count == 0;
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to load todo lists");
            HasError = true;
            ErrorMessage = "Failed to load todo lists. Please try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private void ShowCreateForm()
    {
        NewListTitle = string.Empty;
        NewListDescription = null;
        IsCreateFormVisible = true;
    }

    [RelayCommand]
    private void HideCreateForm()
    {
        IsCreateFormVisible = false;
        NewListTitle = string.Empty;
        NewListDescription = null;
    }

    [RelayCommand]
    private async Task CreateListAsync()
    {
        if (string.IsNullOrWhiteSpace(NewListTitle)) return;
        if (IsCreating) return;

        try
        {
            IsCreating = true;
            await _todoService.CreateTodoListAsync(NewListTitle.Trim(), NewListDescription?.Trim());
            HideCreateForm();
            await LoadTodoListsAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to create todo list");
            HasError = true;
            ErrorMessage = "Failed to create todo list. Please try again.";
        }
        finally
        {
            IsCreating = false;
        }
    }

    [RelayCommand]
    private void ShowEditForm(TodoListDisplayModel list)
    {
        EditingListId = list.Id;
        EditListTitle = list.Title;
        EditListDescription = list.Description;
        IsEditFormVisible = true;
    }

    [RelayCommand]
    private void HideEditForm()
    {
        IsEditFormVisible = false;
        EditingListId = Guid.Empty;
        EditListTitle = string.Empty;
        EditListDescription = null;
    }

    [RelayCommand]
    private async Task UpdateListAsync()
    {
        if (string.IsNullOrWhiteSpace(EditListTitle)) return;
        if (IsEditing) return;

        try
        {
            IsEditing = true;
            await _todoService.UpdateTodoListAsync(EditingListId, EditListTitle.Trim(), EditListDescription?.Trim());
            HideEditForm();
            await LoadTodoListsAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to update todo list");
            HasError = true;
            ErrorMessage = "Failed to update todo list. Please try again.";
        }
        finally
        {
            IsEditing = false;
        }
    }

    [RelayCommand]
    private async Task DeleteListAsync(TodoListDisplayModel list)
    {
        try
        {
            await _todoService.DeleteTodoListAsync(list.Id);
            await LoadTodoListsAsync();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to delete todo list");
            HasError = true;
            ErrorMessage = "Failed to delete todo list. Please try again.";
        }
    }

    [RelayCommand]
    private async Task NavigateToListAsync(TodoListDisplayModel list)
    {
        Log.Information("NavigateToListAsync called with list: {ListId} - {Title}", list?.Id, list?.Title);

        if (list == null)
        {
            Log.Warning("NavigateToListAsync: list is null");
            return;
        }

        try
        {
            var route = $"tododetail?listId={list.Id}";
            Log.Information("Navigating to route: {Route}", route);
            await Shell.Current.GoToAsync(route);
            Log.Information("Navigation completed");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to navigate to todo list detail");
        }
    }

    public void RefreshData()
    {
        _ = LoadTodoListsAsync();
        AdminLayoutViewModel.RefreshUserInfo();
    }
}
