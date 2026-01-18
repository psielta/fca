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

export type RootEpic = Epic<UnknownAction, UnknownAction, RootState>;

const rootEpic = combineEpics(
  loginEpic,
  registerEpic,
  loadUserOnAuthEpic,
  loadUserEpic,
  initAuthEpic,
  logoutEpic,
);

export default rootEpic;
