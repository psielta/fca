import { combineReducers } from '@reduxjs/toolkit';

// Importe seus slices/reducers aqui
// import exampleSlice from '../features/example/exampleSlice';

const rootReducer = combineReducers({
  // Adicione seus reducers aqui
  // example: exampleSlice,
  // Placeholder para evitar reducer vazio
  _placeholder: (state: null = null) => state,
});

export type RootState = ReturnType<typeof rootReducer>;
export default rootReducer;
