import type { Epic } from 'redux-observable';
import { filter, switchMap, map, catchError } from 'rxjs/operators';
import { of, from } from 'rxjs';
import type { UnknownAction } from 'redux';
import type { RootState } from '../../store/rootReducer';
import { Client, AddRoleRequest, AddPermissionRequest } from '../../services/api/generated';
import { apiClient } from '../../services/api';
import {
  loadUsersRequest,
  loadUsersSuccess,
  loadUsersFailure,
  loadUserRequest,
  loadUserSuccess,
  loadUserFailure,
  createUserRequest,
  createUserSuccess,
  createUserFailure,
  updateUserRequest,
  updateUserSuccess,
  updateUserFailure,
  deleteUserRequest,
  deleteUserSuccess,
  deleteUserFailure,
  loadRolesRequest,
  loadRolesSuccess,
  loadRolesFailure,
  loadPermissionsRequest,
  loadPermissionsSuccess,
  loadPermissionsFailure,
  addUserRoleRequest,
  addUserRoleSuccess,
  addUserRoleFailure,
  removeUserRoleRequest,
  removeUserRoleSuccess,
  removeUserRoleFailure,
  addUserPermissionRequest,
  addUserPermissionSuccess,
  addUserPermissionFailure,
  removeUserPermissionRequest,
  removeUserPermissionSuccess,
  removeUserPermissionFailure,
} from './usersSlice';

const client = new Client('http://localhost:5000', apiClient);

const extractErrorMessage = (error: unknown): string => {
  if (error && typeof error === 'object') {
    const err = error as { response?: { data?: { message?: string; title?: string } }; message?: string };
    return err.response?.data?.message || err.response?.data?.title || err.message || 'Erro desconhecido';
  }
  return 'Erro desconhecido';
};

// Load users list
export const loadUsersEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadUsersRequest.match),
    switchMap(() =>
      from(client.usersAll()).pipe(
        map((users) => loadUsersSuccess(users)),
        catchError((error) => of(loadUsersFailure(extractErrorMessage(error))))
      )
    )
  );

// Load single user
export const loadUserEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadUserRequest.match),
    switchMap((action) =>
      from(client.usersGET(action.payload)).pipe(
        map((user) => loadUserSuccess(user)),
        catchError((error) => of(loadUserFailure(extractErrorMessage(error))))
      )
    )
  );

// Create user
export const createUserEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(createUserRequest.match),
    switchMap((action) =>
      from(client.usersPOST(action.payload)).pipe(
        map((response) => createUserSuccess(response)),
        catchError((error) => of(createUserFailure(extractErrorMessage(error))))
      )
    )
  );

// Update user
export const updateUserEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(updateUserRequest.match),
    switchMap((action) =>
      from(client.usersPUT(action.payload.id, action.payload.data)).pipe(
        map(() =>
          updateUserSuccess({
            id: action.payload.id,
            fullName: action.payload.data.fullName || '',
          })
        ),
        catchError((error) => of(updateUserFailure(extractErrorMessage(error))))
      )
    )
  );

// Delete user
export const deleteUserEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(deleteUserRequest.match),
    switchMap((action) =>
      from(client.usersDELETE(action.payload)).pipe(
        map(() => deleteUserSuccess(action.payload)),
        catchError((error) => of(deleteUserFailure(extractErrorMessage(error))))
      )
    )
  );

// Load available roles
export const loadRolesEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadRolesRequest.match),
    switchMap(() =>
      from(client.rolesAll()).pipe(
        map((roles) => loadRolesSuccess(roles)),
        catchError((error) => of(loadRolesFailure(extractErrorMessage(error))))
      )
    )
  );

// Load available permissions
export const loadPermissionsEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadPermissionsRequest.match),
    switchMap(() =>
      from(client.permissionsAll()).pipe(
        map((permissions) => loadPermissionsSuccess(permissions)),
        catchError((error) => of(loadPermissionsFailure(extractErrorMessage(error))))
      )
    )
  );

// Add role to user
export const addUserRoleEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(addUserRoleRequest.match),
    switchMap((action) => {
      const request = new AddRoleRequest({ roleName: action.payload.role });
      return from(client.rolesPOST(action.payload.userId, request)).pipe(
        map(() => addUserRoleSuccess(action.payload)),
        catchError((error) => of(addUserRoleFailure(extractErrorMessage(error))))
      );
    })
  );

// Remove role from user
export const removeUserRoleEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(removeUserRoleRequest.match),
    switchMap((action) =>
      from(client.rolesDELETE(action.payload.userId, action.payload.role)).pipe(
        map(() => removeUserRoleSuccess(action.payload)),
        catchError((error) => of(removeUserRoleFailure(extractErrorMessage(error))))
      )
    )
  );

// Add permission to user
export const addUserPermissionEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(addUserPermissionRequest.match),
    switchMap((action) => {
      const request = new AddPermissionRequest({ permission: action.payload.permission });
      return from(client.permissionsPOST(action.payload.userId, request)).pipe(
        map(() => addUserPermissionSuccess(action.payload)),
        catchError((error) => of(addUserPermissionFailure(extractErrorMessage(error))))
      );
    })
  );

// Remove permission from user
// Using the generated client's permissionsDELETE method
export const removeUserPermissionEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(removeUserPermissionRequest.match),
    switchMap((action) =>
      from(client.permissionsDELETE(action.payload.userId, action.payload.permission)).pipe(
        map(() => removeUserPermissionSuccess(action.payload)),
        catchError((error) => of(removeUserPermissionFailure(extractErrorMessage(error))))
      )
    )
  );
