import { createSlice } from '@reduxjs/toolkit';
import type { PayloadAction } from '@reduxjs/toolkit';
import type {
  IUserDto,
  IUserSummaryDto,
  ICreateUserCommand,
  IUpdateUserCommand,
  ICreateUserResponse,
  IPermissionDefinition,
} from '../../services/api/generated';
import type { UsersState, User, UserSummary, PermissionDefinition } from './users.types';

const initialState: UsersState = {
  users: [],
  selectedUser: null,
  availableRoles: [],
  availablePermissions: [],
  loadingState: 'idle',
  saveState: 'idle',
  deleteState: 'idle',
  rolesState: 'idle',
  permissionsState: 'idle',
  error: null,
};

const usersSlice = createSlice({
  name: 'users',
  initialState,
  reducers: {
    // Load users list
    loadUsersRequest(state) {
      state.loadingState = 'pending';
      state.error = null;
    },
    loadUsersSuccess(state, action: PayloadAction<IUserSummaryDto[]>) {
      state.loadingState = 'completed';
      state.users = action.payload;
    },
    loadUsersFailure(state, action: PayloadAction<string>) {
      state.loadingState = 'error';
      state.error = action.payload;
    },

    // Load single user
    loadUserRequest(state, _action: PayloadAction<string>) {
      state.loadingState = 'pending';
      state.error = null;
    },
    loadUserSuccess(state, action: PayloadAction<IUserDto>) {
      state.loadingState = 'completed';
      state.selectedUser = action.payload;
    },
    loadUserFailure(state, action: PayloadAction<string>) {
      state.loadingState = 'error';
      state.error = action.payload;
    },

    // Create user
    createUserRequest(state, _action: PayloadAction<ICreateUserCommand>) {
      state.saveState = 'pending';
      state.error = null;
    },
    createUserSuccess(state, action: PayloadAction<ICreateUserResponse>) {
      state.saveState = 'completed';
      // Add new user to list
      const newUser: UserSummary = {
        id: action.payload.id,
        email: action.payload.email,
        fullName: action.payload.fullName,
        roles: [],
        permissions: [],
      };
      state.users.push(newUser);
    },
    createUserFailure(state, action: PayloadAction<string>) {
      state.saveState = 'error';
      state.error = action.payload;
    },

    // Update user
    updateUserRequest(state, _action: PayloadAction<{ id: string; data: IUpdateUserCommand }>) {
      state.saveState = 'pending';
      state.error = null;
    },
    updateUserSuccess(state, action: PayloadAction<{ id: string; fullName: string }>) {
      state.saveState = 'completed';
      // Update user in list
      const index = state.users.findIndex((u) => u.id === action.payload.id);
      if (index !== -1) {
        state.users[index].fullName = action.payload.fullName;
      }
      // Update selected user if it's the same
      if (state.selectedUser?.id === action.payload.id) {
        state.selectedUser.fullName = action.payload.fullName;
      }
    },
    updateUserFailure(state, action: PayloadAction<string>) {
      state.saveState = 'error';
      state.error = action.payload;
    },

    // Delete user
    deleteUserRequest(state, _action: PayloadAction<string>) {
      state.deleteState = 'pending';
      state.error = null;
    },
    deleteUserSuccess(state, action: PayloadAction<string>) {
      state.deleteState = 'completed';
      state.users = state.users.filter((u) => u.id !== action.payload);
      if (state.selectedUser?.id === action.payload) {
        state.selectedUser = null;
      }
    },
    deleteUserFailure(state, action: PayloadAction<string>) {
      state.deleteState = 'error';
      state.error = action.payload;
    },

    // Load available roles
    loadRolesRequest(state) {
      state.rolesState = 'pending';
    },
    loadRolesSuccess(state, action: PayloadAction<string[]>) {
      state.rolesState = 'completed';
      state.availableRoles = action.payload;
    },
    loadRolesFailure(state, action: PayloadAction<string>) {
      state.rolesState = 'error';
      state.error = action.payload;
    },

    // Load available permissions
    loadPermissionsRequest(state) {
      state.permissionsState = 'pending';
    },
    loadPermissionsSuccess(state, action: PayloadAction<IPermissionDefinition[]>) {
      state.permissionsState = 'completed';
      state.availablePermissions = action.payload;
    },
    loadPermissionsFailure(state, action: PayloadAction<string>) {
      state.permissionsState = 'error';
      state.error = action.payload;
    },

    // Add role to user
    addUserRoleRequest(state, _action: PayloadAction<{ userId: string; role: string }>) {
      state.saveState = 'pending';
      state.error = null;
    },
    addUserRoleSuccess(state, action: PayloadAction<{ userId: string; role: string }>) {
      state.saveState = 'completed';
      // Update user in list
      const userIndex = state.users.findIndex((u) => u.id === action.payload.userId);
      if (userIndex !== -1 && state.users[userIndex].roles) {
        if (!state.users[userIndex].roles!.includes(action.payload.role)) {
          state.users[userIndex].roles!.push(action.payload.role);
        }
      }
      // Update selected user
      if (state.selectedUser?.id === action.payload.userId && state.selectedUser.roles) {
        if (!state.selectedUser.roles.includes(action.payload.role)) {
          state.selectedUser.roles.push(action.payload.role);
        }
      }
    },
    addUserRoleFailure(state, action: PayloadAction<string>) {
      state.saveState = 'error';
      state.error = action.payload;
    },

    // Remove role from user
    removeUserRoleRequest(state, _action: PayloadAction<{ userId: string; role: string }>) {
      state.saveState = 'pending';
      state.error = null;
    },
    removeUserRoleSuccess(state, action: PayloadAction<{ userId: string; role: string }>) {
      state.saveState = 'completed';
      // Update user in list
      const userIndex = state.users.findIndex((u) => u.id === action.payload.userId);
      if (userIndex !== -1 && state.users[userIndex].roles) {
        state.users[userIndex].roles = state.users[userIndex].roles!.filter(
          (r) => r !== action.payload.role
        );
      }
      // Update selected user
      if (state.selectedUser?.id === action.payload.userId && state.selectedUser.roles) {
        state.selectedUser.roles = state.selectedUser.roles.filter(
          (r) => r !== action.payload.role
        );
      }
    },
    removeUserRoleFailure(state, action: PayloadAction<string>) {
      state.saveState = 'error';
      state.error = action.payload;
    },

    // Add permission to user
    addUserPermissionRequest(state, _action: PayloadAction<{ userId: string; permission: string }>) {
      state.saveState = 'pending';
      state.error = null;
    },
    addUserPermissionSuccess(state, action: PayloadAction<{ userId: string; permission: string }>) {
      state.saveState = 'completed';
      // Update user in list
      const userIndex = state.users.findIndex((u) => u.id === action.payload.userId);
      if (userIndex !== -1 && state.users[userIndex].permissions) {
        if (!state.users[userIndex].permissions!.includes(action.payload.permission)) {
          state.users[userIndex].permissions!.push(action.payload.permission);
        }
      }
      // Update selected user
      if (state.selectedUser?.id === action.payload.userId && state.selectedUser.permissions) {
        if (!state.selectedUser.permissions.includes(action.payload.permission)) {
          state.selectedUser.permissions.push(action.payload.permission);
        }
      }
    },
    addUserPermissionFailure(state, action: PayloadAction<string>) {
      state.saveState = 'error';
      state.error = action.payload;
    },

    // Remove permission from user
    removeUserPermissionRequest(state, _action: PayloadAction<{ userId: string; permission: string }>) {
      state.saveState = 'pending';
      state.error = null;
    },
    removeUserPermissionSuccess(state, action: PayloadAction<{ userId: string; permission: string }>) {
      state.saveState = 'completed';
      // Update user in list
      const userIndex = state.users.findIndex((u) => u.id === action.payload.userId);
      if (userIndex !== -1 && state.users[userIndex].permissions) {
        state.users[userIndex].permissions = state.users[userIndex].permissions!.filter(
          (p) => p !== action.payload.permission
        );
      }
      // Update selected user
      if (state.selectedUser?.id === action.payload.userId && state.selectedUser.permissions) {
        state.selectedUser.permissions = state.selectedUser.permissions.filter(
          (p) => p !== action.payload.permission
        );
      }
    },
    removeUserPermissionFailure(state, action: PayloadAction<string>) {
      state.saveState = 'error';
      state.error = action.payload;
    },

    // Clear selected user
    clearSelectedUser(state) {
      state.selectedUser = null;
    },

    // Reset states
    resetSaveState(state) {
      state.saveState = 'idle';
      state.error = null;
    },
    resetDeleteState(state) {
      state.deleteState = 'idle';
      state.error = null;
    },
    resetError(state) {
      state.error = null;
    },
  },
});

export const {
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
  clearSelectedUser,
  resetSaveState,
  resetDeleteState,
  resetError,
} = usersSlice.actions;

export default usersSlice.reducer;

// Selectors
export const selectUsers = (state: { users: UsersState }) => state.users.users;
export const selectSelectedUser = (state: { users: UsersState }) => state.users.selectedUser;
export const selectUsersLoadingState = (state: { users: UsersState }) => state.users.loadingState;
export const selectUsersSaveState = (state: { users: UsersState }) => state.users.saveState;
export const selectUsersDeleteState = (state: { users: UsersState }) => state.users.deleteState;
export const selectAvailableRoles = (state: { users: UsersState }) => state.users.availableRoles;
export const selectAvailablePermissions = (state: { users: UsersState }) => state.users.availablePermissions;
export const selectUsersError = (state: { users: UsersState }) => state.users.error;
export const selectRolesState = (state: { users: UsersState }) => state.users.rolesState;
export const selectPermissionsState = (state: { users: UsersState }) => state.users.permissionsState;
