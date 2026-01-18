import { combineEpics } from 'redux-observable';
import type { Epic } from 'redux-observable';
import type { RootState } from './rootReducer';
import type { UnknownAction } from 'redux';

// Importe seus epics aqui
// import { exampleEpic } from '../features/example/exampleEpic';

export type RootEpic = Epic<UnknownAction, UnknownAction, RootState>;

const rootEpic = combineEpics(
  // Adicione seus epics aqui
  // exampleEpic,
);

export default rootEpic;
