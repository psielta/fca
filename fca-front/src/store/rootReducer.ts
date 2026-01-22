import { combineReducers } from '@reduxjs/toolkit';
import { authReducer } from '../features/auth';
import { usersReducer } from '../features/users';
import { todosReducer } from '../features/todos';

const rootReducer = combineReducers({
  auth: authReducer,
  users: usersReducer,
  todos: todosReducer,
});

export type RootState = ReturnType<typeof rootReducer>;
export default rootReducer;
