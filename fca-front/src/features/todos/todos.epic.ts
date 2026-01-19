import type { Epic } from 'redux-observable';
import { filter, switchMap, map, catchError } from 'rxjs/operators';
import { of, from } from 'rxjs';
import type { UnknownAction } from 'redux';
import type { RootState } from '../../store/rootReducer';
import {
  Client,
  CreateTodoListCommand,
  UpdateTodoListCommand,
  CreateTodoItemCommand,
  UpdateTodoItemCommand,
} from '../../services/api/generated';
import { apiClient } from '../../services/api';
import {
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
} from './todosSlice';

const client = new Client('http://localhost:5000', apiClient);

const extractErrorMessage = (error: unknown): string => {
  if (error && typeof error === 'object') {
    const err = error as { response?: { data?: { message?: string; title?: string } }; message?: string };
    return err.response?.data?.message || err.response?.data?.title || err.message || 'Erro desconhecido';
  }
  return 'Erro desconhecido';
};

const DEFAULT_PAGE_SIZE = 10;

// ========== TodoLists Epics ==========

// Load todo lists (paginated)
export const loadTodoListsEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$, state$) =>
  action$.pipe(
    filter(loadTodoListsRequest.match),
    switchMap((action) => {
      const page = action.payload.page || state$.value.todos.todoListsPage || 1;
      return from(client.todoListsGET(page, DEFAULT_PAGE_SIZE)).pipe(
        map((response) => loadTodoListsSuccess(response)),
        catchError((error) => of(loadTodoListsFailure(extractErrorMessage(error))))
      );
    })
  );

// Load single todo list
export const loadTodoListEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadTodoListRequest.match),
    switchMap((action) =>
      from(client.todoListsGET2(action.payload)).pipe(
        map((response) => loadTodoListSuccess(response)),
        catchError((error) => of(loadTodoListFailure(extractErrorMessage(error))))
      )
    )
  );

// Create todo list
export const createTodoListEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(createTodoListRequest.match),
    switchMap((action) => {
      const command = new CreateTodoListCommand({
        title: action.payload.title,
        description: action.payload.description,
      });
      return from(client.todoListsPOST(command)).pipe(
        map((response) => createTodoListSuccess(response)),
        catchError((error) => of(createTodoListFailure(extractErrorMessage(error))))
      );
    })
  );

// Update todo list
export const updateTodoListEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(updateTodoListRequest.match),
    switchMap((action) => {
      const command = new UpdateTodoListCommand({
        id: action.payload.id,
        title: action.payload.title,
        description: action.payload.description,
      });
      return from(client.todoListsPUT(action.payload.id, command)).pipe(
        map(() => updateTodoListSuccess(action.payload)),
        catchError((error) => of(updateTodoListFailure(extractErrorMessage(error))))
      );
    })
  );

// Delete todo list
export const deleteTodoListEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(deleteTodoListRequest.match),
    switchMap((action) =>
      from(client.todoListsDELETE(action.payload)).pipe(
        map(() => deleteTodoListSuccess(action.payload)),
        catchError((error) => of(deleteTodoListFailure(extractErrorMessage(error))))
      )
    )
  );

// ========== TodoItems Epics ==========

// Load todo items (paginated with filters)
export const loadTodoItemsEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$, state$) =>
  action$.pipe(
    filter(loadTodoItemsRequest.match),
    switchMap((action) => {
      const { todoListId, page, isCompleted, priority } = action.payload;
      const currentState = state$.value.todos;
      const actualPage = page ?? currentState.todoItemsPage ?? 1;
      const actualIsCompleted = isCompleted ?? currentState.itemsFilterCompleted ?? undefined;
      const actualPriority = priority ?? currentState.itemsFilterPriority ?? undefined;

      return from(
        client.todoItemsGET(
          todoListId,
          actualIsCompleted ?? undefined,
          actualPriority ?? undefined,
          actualPage,
          DEFAULT_PAGE_SIZE
        )
      ).pipe(
        map((response) => loadTodoItemsSuccess(response)),
        catchError((error) => of(loadTodoItemsFailure(extractErrorMessage(error))))
      );
    })
  );

// Load single todo item
export const loadTodoItemEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadTodoItemRequest.match),
    switchMap((action) =>
      from(client.todoItemsGET2(action.payload)).pipe(
        map((response) => loadTodoItemSuccess(response)),
        catchError((error) => of(loadTodoItemFailure(extractErrorMessage(error))))
      )
    )
  );

// Create todo item
export const createTodoItemEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(createTodoItemRequest.match),
    switchMap((action) => {
      const command = new CreateTodoItemCommand({
        todoListId: action.payload.todoListId,
        title: action.payload.title,
        description: action.payload.description,
        dueDate: action.payload.dueDate,
        priority: action.payload.priority,
      });
      return from(client.todoItemsPOST(command)).pipe(
        map((response) => createTodoItemSuccess(response)),
        catchError((error) => of(createTodoItemFailure(extractErrorMessage(error))))
      );
    })
  );

// Update todo item
export const updateTodoItemEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(updateTodoItemRequest.match),
    switchMap((action) => {
      const command = new UpdateTodoItemCommand({
        id: action.payload.id,
        title: action.payload.title,
        description: action.payload.description,
        dueDate: action.payload.dueDate,
        priority: action.payload.priority,
      });
      return from(client.todoItemsPUT(action.payload.id, command)).pipe(
        map(() => updateTodoItemSuccess(action.payload)),
        catchError((error) => of(updateTodoItemFailure(extractErrorMessage(error))))
      );
    })
  );

// Delete todo item
export const deleteTodoItemEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(deleteTodoItemRequest.match),
    switchMap((action) =>
      from(client.todoItemsDELETE(action.payload)).pipe(
        map(() => deleteTodoItemSuccess(action.payload)),
        catchError((error) => of(deleteTodoItemFailure(extractErrorMessage(error))))
      )
    )
  );

// Complete todo item
export const completeTodoItemEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(completeTodoItemRequest.match),
    switchMap((action) =>
      from(client.complete(action.payload)).pipe(
        map(() => completeTodoItemSuccess(action.payload)),
        catchError((error) => of(completeTodoItemFailure(extractErrorMessage(error))))
      )
    )
  );

// Incomplete todo item (revert from completed)
export const incompleteTodoItemEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(incompleteTodoItemRequest.match),
    switchMap((action) =>
      from(client.incomplete(action.payload)).pipe(
        map(() => incompleteTodoItemSuccess(action.payload)),
        catchError((error) => of(incompleteTodoItemFailure(extractErrorMessage(error))))
      )
    )
  );
