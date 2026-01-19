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

// Re-export API types for convenience
export type TodoList = ITodoListDto;
export type TodoListDetail = ITodoListDetailDto;
export type TodoItem = ITodoItemDto;
export type TodoItemDetail = ITodoItemDetailDto;
export type TodoListPaginatedList = ITodoListDtoPaginatedList;
export type TodoItemPaginatedList = ITodoItemDtoPaginatedList;
export type CreateTodoListResponse = ICreateTodoListResponse;
export type CreateTodoItemResponse = ICreateTodoItemResponse;
export { TodoPriority };

// Priority labels and colors
export const PRIORITY_LABELS: Record<TodoPriority, string> = {
  [TodoPriority._0]: 'Baixa',
  [TodoPriority._1]: 'Media',
  [TodoPriority._2]: 'Alta',
  [TodoPriority._3]: 'Critica',
};

export const PRIORITY_COLORS: Record<TodoPriority, 'info' | 'warning' | 'danger' | 'success'> = {
  [TodoPriority._0]: 'info',
  [TodoPriority._1]: 'warning',
  [TodoPriority._2]: 'danger',
  [TodoPriority._3]: 'danger',
};

// Form input types
export interface CreateTodoListInput {
  title: string;
  description?: string;
}

export interface UpdateTodoListInput {
  id: string;
  title: string;
  description?: string;
}

export interface CreateTodoItemInput {
  todoListId: string;
  title: string;
  description?: string;
  dueDate?: Date;
  priority: TodoPriority;
}

export interface UpdateTodoItemInput {
  id: string;
  title: string;
  description?: string;
  dueDate?: Date;
  priority: TodoPriority;
}

// Loading states
export type LoadingState = 'idle' | 'pending' | 'completed' | 'error';

// State types
export interface TodosState {
  // TodoLists
  todoLists: TodoList[];
  selectedTodoList: TodoListDetail | null;
  todoListsLoadingState: LoadingState;
  todoListsSaveState: LoadingState;
  todoListsDeleteState: LoadingState;

  // TodoItems
  todoItems: TodoItem[];
  selectedTodoItem: TodoItemDetail | null;
  todoItemsLoadingState: LoadingState;
  todoItemsSaveState: LoadingState;
  todoItemsDeleteState: LoadingState;
  todoItemsCompleteState: LoadingState;

  // Pagination - TodoLists
  todoListsPage: number;
  todoListsTotalPages: number;
  todoListsTotalCount: number;

  // Pagination - TodoItems
  todoItemsPage: number;
  todoItemsTotalPages: number;
  todoItemsTotalCount: number;

  // Filters
  itemsFilterCompleted: boolean | null;
  itemsFilterPriority: TodoPriority | null;

  // Current list ID for items operations
  currentTodoListId: string | null;

  // Error
  error: string | null;
}

// Permission constants for TodoLists
export const TODO_LIST_PERMISSIONS = {
  VIEW: 'TodoLists.View',
  CREATE: 'TodoLists.Create',
  EDIT: 'TodoLists.Edit',
  DELETE: 'TodoLists.Delete',
} as const;

// Permission constants for TodoItems
export const TODO_ITEM_PERMISSIONS = {
  VIEW: 'TodoItems.View',
  CREATE: 'TodoItems.Create',
  EDIT: 'TodoItems.Edit',
  DELETE: 'TodoItems.Delete',
  COMPLETE: 'TodoItems.Complete',
} as const;
