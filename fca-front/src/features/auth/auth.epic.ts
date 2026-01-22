import type { Epic } from 'redux-observable';
import { filter, switchMap, map, catchError, tap, mergeMap } from 'rxjs/operators';
import { of, from, EMPTY } from 'rxjs';
import type { UnknownAction } from 'redux';
import type { RootState } from '../../store/rootReducer';
import { Client } from '../../services/api/generated';
import { apiClient } from '../../services/api';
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

const client = new Client('http://localhost:5000', apiClient);

// Login Epic
export const loginEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loginRequest.match),
    switchMap((action) =>
      from(client.login(action.payload)).pipe(
        tap((response) => {
          if (response.token) {
            localStorage.setItem('auth_token', response.token);
          }
        }),
        map((response) => loginSuccess(response)),
        catchError((error) => {
          const message = error?.response?.data?.message || error?.message || 'Erro ao fazer login';
          return of(loginFailure(message));
        })
      )
    )
  );

// Register Epic
export const registerEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(registerRequest.match),
    switchMap((action) =>
      from(client.register(action.payload)).pipe(
        tap((response) => {
          if (response.token) {
            localStorage.setItem('auth_token', response.token);
          }
        }),
        map((response) => registerSuccess(response)),
        catchError((error) => {
          const message = error?.response?.data?.message || error?.message || 'Erro ao registrar';
          return of(registerFailure(message));
        })
      )
    )
  );

// Load User Epic (triggered after login/register success or on init)
export const loadUserOnAuthEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter((action) => loginSuccess.match(action) || registerSuccess.match(action)),
    map(() => loadUserRequest())
  );

// Load User Epic
export const loadUserEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(loadUserRequest.match),
    switchMap(() =>
      from(client.me()).pipe(
        map((response) => loadUserSuccess(response)),
        catchError((error) => {
          const message = error?.response?.data?.message || error?.message || 'Erro ao carregar usuário';
          localStorage.removeItem('auth_token');
          return of(loadUserFailure(message));
        })
      )
    )
  );

// Init Auth Epic - Load user if token exists
export const initAuthEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$, state$) =>
  action$.pipe(
    filter(initAuth.match),
    mergeMap(() => {
      const token = state$.value.auth.token;
      if (token) {
        return of(loadUserRequest());
      }
      return EMPTY;
    })
  );

// Logout Epic
export const logoutEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(logout.match),
    tap(() => {
      localStorage.removeItem('auth_token');
    }),
    mergeMap(() => EMPTY)
  );
