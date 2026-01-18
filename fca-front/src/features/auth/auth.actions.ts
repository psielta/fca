import type { ILoginCommand, IRegisterCommand } from '../../services/api/generated';
import {
  loginRequest,
  loginSuccess,
  loginFailure,
  registerRequest,
  registerSuccess,
  registerFailure,
  loadUserRequest,
  loadUserSuccess,
  loadUserFailure,
  logout,
  initAuth,
} from './authSlice';

// Action payload types for epics
export interface LoginRequestPayload extends ILoginCommand {}
export interface RegisterRequestPayload extends IRegisterCommand {}

// Re-export slice actions for convenience
export {
  loginRequest,
  loginSuccess,
  loginFailure,
  registerRequest,
  registerSuccess,
  registerFailure,
  loadUserRequest,
  loadUserSuccess,
  loadUserFailure,
  logout,
  initAuth,
};

// Action types for epic filtering
export type LoginRequestAction = ReturnType<typeof loginRequest>;
export type LoginSuccessAction = ReturnType<typeof loginSuccess>;
export type LoginFailureAction = ReturnType<typeof loginFailure>;
export type RegisterRequestAction = ReturnType<typeof registerRequest>;
export type RegisterSuccessAction = ReturnType<typeof registerSuccess>;
export type RegisterFailureAction = ReturnType<typeof registerFailure>;
export type LoadUserRequestAction = ReturnType<typeof loadUserRequest>;
export type LoadUserSuccessAction = ReturnType<typeof loadUserSuccess>;
export type LoadUserFailureAction = ReturnType<typeof loadUserFailure>;
export type LogoutAction = ReturnType<typeof logout>;
export type InitAuthAction = ReturnType<typeof initAuth>;
