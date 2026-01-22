import { useCallback } from 'react';
import { useAppSelector, useAppDispatch } from '../store';
import { selectAuth, logout } from '../features/auth';

export function useAuth() {
  const dispatch = useAppDispatch();
  const { user, roles, permissions, status, token } = useAppSelector(selectAuth);

  const hasRole = useCallback(
    (role: string) => roles.includes(role),
    [roles]
  );

  const hasPermission = useCallback(
    (permission: string) => permissions.includes(permission),
    [permissions]
  );

  const hasAnyRole = useCallback(
    (roleList: string[]) => roleList.some((role) => roles.includes(role)),
    [roles]
  );

  const hasAnyPermission = useCallback(
    (permissionList: string[]) =>
      permissionList.some((permission) => permissions.includes(permission)),
    [permissions]
  );

  const hasAllRoles = useCallback(
    (roleList: string[]) => roleList.every((role) => roles.includes(role)),
    [roles]
  );

  const hasAllPermissions = useCallback(
    (permissionList: string[]) =>
      permissionList.every((permission) => permissions.includes(permission)),
    [permissions]
  );

  const isAuthenticated = status === 'authenticated' && !!token;
  const isLoading = status === 'loading';

  const doLogout = useCallback(() => {
    dispatch(logout());
  }, [dispatch]);

  return {
    user,
    roles,
    permissions,
    status,
    token,
    isAuthenticated,
    isLoading,
    hasRole,
    hasPermission,
    hasAnyRole,
    hasAnyPermission,
    hasAllRoles,
    hasAllPermissions,
    logout: doLogout,
  };
}

export default useAuth;
