import { combineReducers } from '@reduxjs/toolkit';
import { authReducer } from '../features/auth';
import { usersReducer } from '../features/users';

const rootReducer = combineReducers({
  auth: authReducer,
  users: usersReducer,
});

export type RootState = ReturnType<typeof rootReducer>;
export default rootReducer;
