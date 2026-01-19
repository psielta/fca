import { combineEpics } from 'redux-observable';
import type { Epic } from 'redux-observable';
import type { RootState } from './rootReducer';
import type { UnknownAction } from 'redux';
import {
  loginEpic,
  registerEpic,
  loadUserOnAuthEpic,
  loadUserEpic,
  initAuthEpic,
  logoutEpic,
} from '../features/auth';
import {
  loadUsersEpic,
  loadUserEpic as loadSingleUserEpic,
  createUserEpic,
  updateUserEpic,
  deleteUserEpic,
  loadRolesEpic,
  loadPermissionsEpic,
  addUserRoleEpic,
  removeUserRoleEpic,
  addUserPermissionEpic,
  removeUserPermissionEpic,
} from '../features/users';

export type RootEpic = Epic<UnknownAction, UnknownAction, RootState>;

const rootEpic = combineEpics(
  // Auth epics
  loginEpic,
  registerEpic,
  loadUserOnAuthEpic,
  loadUserEpic,
  initAuthEpic,
  logoutEpic,
  // Users epics
  loadUsersEpic,
  loadSingleUserEpic,
  createUserEpic,
  updateUserEpic,
  deleteUserEpic,
  loadRolesEpic,
  loadPermissionsEpic,
  addUserRoleEpic,
  removeUserRoleEpic,
  addUserPermissionEpic,
  removeUserPermissionEpic,
);

export default rootEpic;
