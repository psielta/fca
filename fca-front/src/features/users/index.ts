// Types
export type {
  User,
  UserSummary,
  PermissionDefinition,
  CreateUserInput,
  UpdateUserInput,
  LoadingState,
  UsersState,
} from './users.types';
export { USER_PERMISSIONS } from './users.types';

// Schemas
export { createUserSchema, updateUserSchema } from './users.schemas';
export type { CreateUserFormData, UpdateUserFormData } from './users.schemas';

// Slice and reducer
export { default as usersReducer } from './usersSlice';
export {
  selectUsers,
  selectSelectedUser,
  selectUsersLoadingState,
  selectUsersSaveState,
  selectUsersDeleteState,
  selectAvailableRoles,
  selectAvailablePermissions,
  selectUsersError,
  selectRolesState,
  selectPermissionsState,
} from './usersSlice';

// Actions
export {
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
} from './usersSlice';

// Epics
export {
  loadUsersEpic,
  loadUserEpic,
  createUserEpic,
  updateUserEpic,
  deleteUserEpic,
  loadRolesEpic,
  loadPermissionsEpic,
  addUserRoleEpic,
  removeUserRoleEpic,
  addUserPermissionEpic,
  removeUserPermissionEpic,
} from './users.epic';

// Hooks
export { useUserPermissions } from './hooks/useUserPermissions';

// Components
export { UserList } from './components/UserList';
export { UserForm } from './components/UserForm';
export { UserDetail } from './components/UserDetail';
export { UserRolesManager } from './components/UserRolesManager';
export { UserPermissionsManager } from './components/UserPermissionsManager';
