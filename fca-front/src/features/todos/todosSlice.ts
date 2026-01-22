import { createSlice } from '@reduxjs/toolkit';
import type { PayloadAction } from '@reduxjs/toolkit';
import type {
  ITodoListDto,
  ITodoListDetailDto,
  ITodoItemDto,
  ITodoItemDetailDto,
  ITodoListDtoPaginatedList,
  ITodoItemDtoPaginatedList,
  ICreateTodoListResponse,
  ICreateTodoItemResponse,
} from '../../services/api/generated';
import { TodoPriority } from '../../services/api/generated';
import type {
  TodosState,
  TodoList,
  TodoItem,
  CreateTodoListInput,
  UpdateTodoListInput,
  CreateTodoItemInput,
  UpdateTodoItemInput,
} from './todos.types';

const initialState: TodosState = {
  // TodoLists
  todoLists: [],
  selectedTodoList: null,
  todoListsLoadingState: 'idle',
  todoListsSaveState: 'idle',
  todoListsDeleteState: 'idle',

  // TodoItems
  todoItems: [],
  selectedTodoItem: null,
  todoItemsLoadingState: 'idle',
  todoItemsSaveState: 'idle',
  todoItemsDeleteState: 'idle',
  todoItemsCompleteState: 'idle',

  // Pagination - TodoLists
  todoListsPage: 1,
  todoListsTotalPages: 0,
  todoListsTotalCount: 0,

  // Pagination - TodoItems
  todoItemsPage: 1,
  todoItemsTotalPages: 0,
  todoItemsTotalCount: 0,

  // Filters
  itemsFilterCompleted: null,
  itemsFilterPriority: null,

  // Current list ID
  currentTodoListId: null,

  // Error
  error: null,
};

const todosSlice = createSlice({
  name: 'todos',
  initialState,
  reducers: {
    // ========== TodoLists Actions ==========

    // Load todo lists (paginated)
    loadTodoListsRequest(state, action: PayloadAction<{ page?: number }>) {
      state.todoListsLoadingState = 'pending';
      state.error = null;
      if (action.payload.page) {
        state.todoListsPage = action.payload.page;
      }
    },
    loadTodoListsSuccess(state, action: PayloadAction<ITodoListDtoPaginatedList>) {
      state.todoListsLoadingState = 'completed';
      state.todoLists = action.payload.items || [];
      state.todoListsPage = action.payload.pageNumber || 1;
      state.todoListsTotalPages = action.payload.totalPages || 0;
      state.todoListsTotalCount = action.payload.totalCount || 0;
    },
    loadTodoListsFailure(state, action: PayloadAction<string>) {
      state.todoListsLoadingState = 'error';
      state.error = action.payload;
    },

    // Load single todo list
    loadTodoListRequest(state, _action: PayloadAction<string>) {
      state.todoListsLoadingState = 'pending';
      state.error = null;
    },
    loadTodoListSuccess(state, action: PayloadAction<ITodoListDetailDto>) {
      state.todoListsLoadingState = 'completed';
      state.selectedTodoList = action.payload;
    },
    loadTodoListFailure(state, action: PayloadAction<string>) {
      state.todoListsLoadingState = 'error';
      state.error = action.payload;
    },

    // Create todo list
    createTodoListRequest(state, _action: PayloadAction<CreateTodoListInput>) {
      state.todoListsSaveState = 'pending';
      state.error = null;
    },
    createTodoListSuccess(state, action: PayloadAction<ICreateTodoListResponse>) {
      state.todoListsSaveState = 'completed';
      const newList: TodoList = {
        id: action.payload.id,
        title: action.payload.title,
        description: action.payload.description,
        itemCount: 0,
        completedItemCount: 0,
        createdAt: action.payload.createdAt,
      };
      state.todoLists.unshift(newList);
      state.todoListsTotalCount += 1;
    },
    createTodoListFailure(state, action: PayloadAction<string>) {
      state.todoListsSaveState = 'error';
      state.error = action.payload;
    },

    // Update todo list
    updateTodoListRequest(state, _action: PayloadAction<UpdateTodoListInput>) {
      state.todoListsSaveState = 'pending';
      state.error = null;
    },
    updateTodoListSuccess(state, action: PayloadAction<UpdateTodoListInput>) {
      state.todoListsSaveState = 'completed';
      const index = state.todoLists.findIndex((l) => l.id === action.payload.id);
      if (index !== -1) {
        state.todoLists[index].title = action.payload.title;
        state.todoLists[index].description = action.payload.description;
      }
      if (state.selectedTodoList?.id === action.payload.id) {
        state.selectedTodoList.title = action.payload.title;
        state.selectedTodoList.description = action.payload.description;
      }
    },
    updateTodoListFailure(state, action: PayloadAction<string>) {
      state.todoListsSaveState = 'error';
      state.error = action.payload;
    },

    // Delete todo list
    deleteTodoListRequest(state, _action: PayloadAction<string>) {
      state.todoListsDeleteState = 'pending';
      state.error = null;
    },
    deleteTodoListSuccess(state, action: PayloadAction<string>) {
      state.todoListsDeleteState = 'completed';
      state.todoLists = state.todoLists.filter((l) => l.id !== action.payload);
      state.todoListsTotalCount -= 1;
      if (state.selectedTodoList?.id === action.payload) {
        state.selectedTodoList = null;
      }
    },
    deleteTodoListFailure(state, action: PayloadAction<string>) {
      state.todoListsDeleteState = 'error';
      state.error = action.payload;
    },

    // ========== TodoItems Actions ==========

    // Load todo items (paginated with filters)
    loadTodoItemsRequest(
      state,
      action: PayloadAction<{
        todoListId: string;
        page?: number;
        isCompleted?: boolean | null;
        priority?: TodoPriority | null;
      }>
    ) {
      state.todoItemsLoadingState = 'pending';
      state.error = null;
      state.currentTodoListId = action.payload.todoListId;
      if (action.payload.page !== undefined) {
        state.todoItemsPage = action.payload.page;
      }
      if (action.payload.isCompleted !== undefined) {
        state.itemsFilterCompleted = action.payload.isCompleted;
      }
      if (action.payload.priority !== undefined) {
        state.itemsFilterPriority = action.payload.priority;
      }
    },
    loadTodoItemsSuccess(state, action: PayloadAction<ITodoItemDtoPaginatedList>) {
      state.todoItemsLoadingState = 'completed';
      state.todoItems = action.payload.items || [];
      state.todoItemsPage = action.payload.pageNumber || 1;
      state.todoItemsTotalPages = action.payload.totalPages || 0;
      state.todoItemsTotalCount = action.payload.totalCount || 0;
    },
    loadTodoItemsFailure(state, action: PayloadAction<string>) {
      state.todoItemsLoadingState = 'error';
      state.error = action.payload;
    },

    // Load single todo item
    loadTodoItemRequest(state, _action: PayloadAction<string>) {
      state.todoItemsLoadingState = 'pending';
      state.error = null;
    },
    loadTodoItemSuccess(state, action: PayloadAction<ITodoItemDetailDto>) {
      state.todoItemsLoadingState = 'completed';
      state.selectedTodoItem = action.payload;
    },
    loadTodoItemFailure(state, action: PayloadAction<string>) {
      state.todoItemsLoadingState = 'error';
      state.error = action.payload;
    },

    // Create todo item
    createTodoItemRequest(state, _action: PayloadAction<CreateTodoItemInput>) {
      state.todoItemsSaveState = 'pending';
      state.error = null;
    },
    createTodoItemSuccess(state, action: PayloadAction<ICreateTodoItemResponse>) {
      state.todoItemsSaveState = 'completed';
      const newItem: TodoItem = {
        id: action.payload.id,
        title: action.payload.title,
        description: action.payload.description,
        isCompleted: action.payload.isCompleted || false,
        dueDate: action.payload.dueDate,
        priority: action.payload.priority,
        createdAt: action.payload.createdAt,
      };
      state.todoItems.unshift(newItem);
      state.todoItemsTotalCount += 1;
      // Update list item count
      const listIndex = state.todoLists.findIndex((l) => l.id === state.currentTodoListId);
      if (listIndex !== -1) {
        state.todoLists[listIndex].itemCount = (state.todoLists[listIndex].itemCount || 0) + 1;
      }
    },
    createTodoItemFailure(state, action: PayloadAction<string>) {
      state.todoItemsSaveState = 'error';
      state.error = action.payload;
    },

    // Update todo item
    updateTodoItemRequest(state, _action: PayloadAction<UpdateTodoItemInput>) {
      state.todoItemsSaveState = 'pending';
      state.error = null;
    },
    updateTodoItemSuccess(state, action: PayloadAction<UpdateTodoItemInput>) {
      state.todoItemsSaveState = 'completed';
      const index = state.todoItems.findIndex((i) => i.id === action.payload.id);
      if (index !== -1) {
        state.todoItems[index].title = action.payload.title;
        state.todoItems[index].description = action.payload.description;
        state.todoItems[index].dueDate = action.payload.dueDate;
        state.todoItems[index].priority = action.payload.priority;
      }
      if (state.selectedTodoItem?.id === action.payload.id) {
        state.selectedTodoItem.title = action.payload.title;
        state.selectedTodoItem.description = action.payload.description;
        state.selectedTodoItem.dueDate = action.payload.dueDate;
        state.selectedTodoItem.priority = action.payload.priority;
      }
    },
    updateTodoItemFailure(state, action: PayloadAction<string>) {
      state.todoItemsSaveState = 'error';
      state.error = action.payload;
    },

    // Delete todo item
    deleteTodoItemRequest(state, _action: PayloadAction<string>) {
      state.todoItemsDeleteState = 'pending';
      state.error = null;
    },
    deleteTodoItemSuccess(state, action: PayloadAction<string>) {
      state.todoItemsDeleteState = 'completed';
      const deletedItem = state.todoItems.find((i) => i.id === action.payload);
      state.todoItems = state.todoItems.filter((i) => i.id !== action.payload);
      state.todoItemsTotalCount -= 1;
      if (state.selectedTodoItem?.id === action.payload) {
        state.selectedTodoItem = null;
      }
      // Update list counts
      if (state.currentTodoListId) {
        const listIndex = state.todoLists.findIndex((l) => l.id === state.currentTodoListId);
        if (listIndex !== -1) {
          state.todoLists[listIndex].itemCount = Math.max(
            0,
            (state.todoLists[listIndex].itemCount || 0) - 1
          );
          if (deletedItem?.isCompleted) {
            state.todoLists[listIndex].completedItemCount = Math.max(
              0,
              (state.todoLists[listIndex].completedItemCount || 0) - 1
            );
          }
        }
      }
    },
    deleteTodoItemFailure(state, action: PayloadAction<string>) {
      state.todoItemsDeleteState = 'error';
      state.error = action.payload;
    },

    // Complete todo item
    completeTodoItemRequest(state, _action: PayloadAction<string>) {
      state.todoItemsCompleteState = 'pending';
      state.error = null;
    },
    completeTodoItemSuccess(state, action: PayloadAction<string>) {
      state.todoItemsCompleteState = 'completed';
      const index = state.todoItems.findIndex((i) => i.id === action.payload);
      if (index !== -1) {
        state.todoItems[index].isCompleted = true;
        state.todoItems[index].completedAt = new Date();
      }
      if (state.selectedTodoItem?.id === action.payload) {
        state.selectedTodoItem.isCompleted = true;
        state.selectedTodoItem.completedAt = new Date();
      }
      // Update list completed count
      if (state.currentTodoListId) {
        const listIndex = state.todoLists.findIndex((l) => l.id === state.currentTodoListId);
        if (listIndex !== -1) {
          state.todoLists[listIndex].completedItemCount =
            (state.todoLists[listIndex].completedItemCount || 0) + 1;
        }
      }
    },
    completeTodoItemFailure(state, action: PayloadAction<string>) {
      state.todoItemsCompleteState = 'error';
      state.error = action.payload;
    },

    // Incomplete todo item (revert from completed)
    incompleteTodoItemRequest(state, _action: PayloadAction<string>) {
      state.todoItemsCompleteState = 'pending';
      state.error = null;
    },
    incompleteTodoItemSuccess(state, action: PayloadAction<string>) {
      state.todoItemsCompleteState = 'completed';
      const index = state.todoItems.findIndex((i) => i.id === action.payload);
      if (index !== -1) {
        state.todoItems[index].isCompleted = false;
        state.todoItems[index].completedAt = undefined;
      }
      if (state.selectedTodoItem?.id === action.payload) {
        state.selectedTodoItem.isCompleted = false;
        state.selectedTodoItem.completedAt = undefined;
      }
      // Update list completed count
      if (state.currentTodoListId) {
        const listIndex = state.todoLists.findIndex((l) => l.id === state.currentTodoListId);
        if (listIndex !== -1) {
          state.todoLists[listIndex].completedItemCount = Math.max(
            0,
            (state.todoLists[listIndex].completedItemCount || 0) - 1
          );
        }
      }
    },
    incompleteTodoItemFailure(state, action: PayloadAction<string>) {
      state.todoItemsCompleteState = 'error';
      state.error = action.payload;
    },

    // ========== Utility Actions ==========

    clearSelectedTodoList(state) {
      state.selectedTodoList = null;
    },

    clearSelectedTodoItem(state) {
      state.selectedTodoItem = null;
    },

    clearTodoItems(state) {
      state.todoItems = [];
      state.todoItemsPage = 1;
      state.todoItemsTotalPages = 0;
      state.todoItemsTotalCount = 0;
      state.currentTodoListId = null;
    },

    setItemsFilterCompleted(state, action: PayloadAction<boolean | null>) {
      state.itemsFilterCompleted = action.payload;
      state.todoItemsPage = 1;
    },

    setItemsFilterPriority(state, action: PayloadAction<TodoPriority | null>) {
      state.itemsFilterPriority = action.payload;
      state.todoItemsPage = 1;
    },

    resetTodoListsSaveState(state) {
      state.todoListsSaveState = 'idle';
      state.error = null;
    },

    resetTodoListsDeleteState(state) {
      state.todoListsDeleteState = 'idle';
      state.error = null;
    },

    resetTodoItemsSaveState(state) {
      state.todoItemsSaveState = 'idle';
      state.error = null;
    },

    resetTodoItemsDeleteState(state) {
      state.todoItemsDeleteState = 'idle';
      state.error = null;
    },

    resetTodoItemsCompleteState(state) {
      state.todoItemsCompleteState = 'idle';
      state.error = null;
    },

    resetTodosError(state) {
      state.error = null;
    },
  },
});

// Export actions
export const {
  // TodoLists
  loadTodoListsRequest,
  loadTodoListsSuccess,
  loadTodoListsFailure,
  loadTodoListRequest,
  loadTodoListSuccess,
  loadTodoListFailure,
  createTodoListRequest,
  createTodoListSuccess,
  createTodoListFailure,
  updateTodoListRequest,
  updateTodoListSuccess,
  updateTodoListFailure,
  deleteTodoListRequest,
  deleteTodoListSuccess,
  deleteTodoListFailure,
  // TodoItems
  loadTodoItemsRequest,
  loadTodoItemsSuccess,
  loadTodoItemsFailure,
  loadTodoItemRequest,
  loadTodoItemSuccess,
  loadTodoItemFailure,
  createTodoItemRequest,
  createTodoItemSuccess,
  createTodoItemFailure,
  updateTodoItemRequest,
  updateTodoItemSuccess,
  updateTodoItemFailure,
  deleteTodoItemRequest,
  deleteTodoItemSuccess,
  deleteTodoItemFailure,
  completeTodoItemRequest,
  completeTodoItemSuccess,
  completeTodoItemFailure,
  incompleteTodoItemRequest,
  incompleteTodoItemSuccess,
  incompleteTodoItemFailure,
  // Utilities
  clearSelectedTodoList,
  clearSelectedTodoItem,
  clearTodoItems,
  setItemsFilterCompleted,
  setItemsFilterPriority,
  resetTodoListsSaveState,
  resetTodoListsDeleteState,
  resetTodoItemsSaveState,
  resetTodoItemsDeleteState,
  resetTodoItemsCompleteState,
  resetTodosError,
} = todosSlice.actions;

export default todosSlice.reducer;

// ========== Selectors ==========

// TodoLists selectors
export const selectTodoLists = (state: { todos: TodosState }) => state.todos.todoLists;
export const selectSelectedTodoList = (state: { todos: TodosState }) => state.todos.selectedTodoList;
export const selectTodoListsLoadingState = (state: { todos: TodosState }) =>
  state.todos.todoListsLoadingState;
export const selectTodoListsSaveState = (state: { todos: TodosState }) =>
  state.todos.todoListsSaveState;
export const selectTodoListsDeleteState = (state: { todos: TodosState }) =>
  state.todos.todoListsDeleteState;
export const selectTodoListsPage = (state: { todos: TodosState }) => state.todos.todoListsPage;
export const selectTodoListsTotalPages = (state: { todos: TodosState }) =>
  state.todos.todoListsTotalPages;
export const selectTodoListsTotalCount = (state: { todos: TodosState }) =>
  state.todos.todoListsTotalCount;

// TodoItems selectors
export const selectTodoItems = (state: { todos: TodosState }) => state.todos.todoItems;
export const selectSelectedTodoItem = (state: { todos: TodosState }) => state.todos.selectedTodoItem;
export const selectTodoItemsLoadingState = (state: { todos: TodosState }) =>
  state.todos.todoItemsLoadingState;
export const selectTodoItemsSaveState = (state: { todos: TodosState }) =>
  state.todos.todoItemsSaveState;
export const selectTodoItemsDeleteState = (state: { todos: TodosState }) =>
  state.todos.todoItemsDeleteState;
export const selectTodoItemsCompleteState = (state: { todos: TodosState }) =>
  state.todos.todoItemsCompleteState;
export const selectTodoItemsPage = (state: { todos: TodosState }) => state.todos.todoItemsPage;
export const selectTodoItemsTotalPages = (state: { todos: TodosState }) =>
  state.todos.todoItemsTotalPages;
export const selectTodoItemsTotalCount = (state: { todos: TodosState }) =>
  state.todos.todoItemsTotalCount;

// Filters selectors
export const selectItemsFilterCompleted = (state: { todos: TodosState }) =>
  state.todos.itemsFilterCompleted;
export const selectItemsFilterPriority = (state: { todos: TodosState }) =>
  state.todos.itemsFilterPriority;
export const selectCurrentTodoListId = (state: { todos: TodosState }) =>
  state.todos.currentTodoListId;

// Error selector
export const selectTodosError = (state: { todos: TodosState }) => state.todos.error;
