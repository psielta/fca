import { createSlice } from '@reduxjs/toolkit';
import type { PayloadAction } from '@reduxjs/toolkit';
import type { IAuthResponse, ICurrentUserResponse, ILoginCommand, IRegisterCommand } from '../../services/api/generated';

export interface AuthUser {
  userId: string;
  email: string;
  fullName: string;
  isAdministrator: boolean;
}

export interface AuthState {
  token: string | null;
  user: AuthUser | null;
  roles: string[];
  permissions: string[];
  status: 'idle' | 'loading' | 'authenticated' | 'error';
  error: string | null;
}

const initialState: AuthState = {
  token: null,
  user: null,
  roles: [],
  permissions: [],
  status: 'idle',
  error: null,
};

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    loginRequest(state, _action: PayloadAction<ILoginCommand>) {
      state.status = 'loading';
      state.error = null;
    },
    loginSuccess(state, action: PayloadAction<IAuthResponse>) {
      state.status = 'authenticated';
      state.token = action.payload.token ?? null;
      state.roles = action.payload.roles ?? [];
      state.permissions = action.payload.permissions ?? [];
      state.user = {
        userId: '',
        email: action.payload.email ?? '',
        fullName: action.payload.fullName ?? '',
        isAdministrator: false,
      };
      state.error = null;
    },
    loginFailure(state, action: PayloadAction<string>) {
      state.status = 'error';
      state.error = action.payload;
    },

    registerRequest(state, _action: PayloadAction<IRegisterCommand>) {
      state.status = 'loading';
      state.error = null;
    },
    registerSuccess(state, action: PayloadAction<IAuthResponse>) {
      state.status = 'authenticated';
      state.token = action.payload.token ?? null;
      state.roles = action.payload.roles ?? [];
      state.permissions = action.payload.permissions ?? [];
      state.user = {
        userId: '',
        email: action.payload.email ?? '',
        fullName: action.payload.fullName ?? '',
        isAdministrator: false,
      };
      state.error = null;
    },
    registerFailure(state, action: PayloadAction<string>) {
      state.status = 'error';
      state.error = action.payload;
    },

    loadUserRequest(state) {
      state.status = 'loading';
    },
    loadUserSuccess(state, action: PayloadAction<ICurrentUserResponse>) {
      state.status = 'authenticated';
      state.user = {
        userId: action.payload.userId ?? '',
        email: action.payload.email ?? '',
        fullName: action.payload.fullName ?? '',
        isAdministrator: action.payload.isAdministrator ?? false,
      };
      state.roles = action.payload.roles ?? [];
      state.permissions = action.payload.permissions ?? [];
      state.error = null;
    },
    loadUserFailure(state, action: PayloadAction<string>) {
      state.status = 'error';
      state.token = null;
      state.user = null;
      state.roles = [];
      state.permissions = [];
      state.error = action.payload;
    },

    logout(state) {
      state.token = null;
      state.user = null;
      state.roles = [];
      state.permissions = [];
      state.status = 'idle';
      state.error = null;
    },

    initAuth(state) {
      const token = localStorage.getItem('auth_token');
      if (token) {
        state.token = token;
        state.status = 'loading';
      }
    },
  },
});

export const {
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
} = authSlice.actions;

export default authSlice.reducer;

// Selectors
export const selectAuth = (state: { auth: AuthState }) => state.auth;
export const selectIsAuthenticated = (state: { auth: AuthState }) =>
  state.auth.status === 'authenticated' && !!state.auth.token;
export const selectUser = (state: { auth: AuthState }) => state.auth.user;
export const selectAuthStatus = (state: { auth: AuthState }) => state.auth.status;
export const selectAuthError = (state: { auth: AuthState }) => state.auth.error;
