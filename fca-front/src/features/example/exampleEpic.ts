import type { Epic } from 'redux-observable';
import { filter, map, catchError, switchMap, delay } from 'rxjs/operators';
import { of } from 'rxjs';
import type { UnknownAction } from 'redux';
import type { RootState } from '../../store/rootReducer';
import { fetchDataStart, fetchDataSuccess, fetchDataFailure } from './exampleSlice';

// Exemplo de epic que escuta fetchDataStart e simula uma chamada assíncrona
export const fetchDataEpic: Epic<UnknownAction, UnknownAction, RootState> = (action$) =>
  action$.pipe(
    filter(fetchDataStart.match),
    switchMap(() =>
      // Simula uma chamada de API
      of(['item1', 'item2', 'item3']).pipe(
        delay(1000),
        map((data) => fetchDataSuccess(data)),
        catchError((error: Error) => of(fetchDataFailure(error.message)))
      )
    )
  );
