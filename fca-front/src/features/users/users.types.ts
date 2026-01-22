import type { IUserDto, IUserSummaryDto, IPermissionDefinition } from '../../services/api/generated';

// Re-export API types for convenience
export type User = IUserDto;
export type UserSummary = IUserSummaryDto;
export type PermissionDefinition = IPermissionDefinition;

// Form input types
export interface CreateUserInput {
  email: string;
  password: string;
  fullName: string;
}

export interface UpdateUserInput {
  id: string;
  fullName: string;
}

// State types
export type LoadingState = 'idle' | 'pending' | 'completed' | 'error';

export interface UsersState {
  users: UserSummary[];
  selectedUser: User | null;
  availableRoles: string[];
  availablePermissions: PermissionDefinition[];
  loadingState: LoadingState;
  saveState: LoadingState;
  deleteState: LoadingState;
  rolesState: LoadingState;
  permissionsState: LoadingState;
  error: string | null;
}

// Permission constants for Users module
export const USER_PERMISSIONS = {
  VIEW: 'Users.View',
  CREATE: 'Users.Create',
  EDIT: 'Users.Edit',
  DELETE: 'Users.Delete',
  MANAGE_ROLES: 'Users.ManageRoles',
  MANAGE_PERMISSIONS: 'Users.ManagePermissions',
} as const;
