import { useMemo } from 'react';
import { useAuth } from '../../../hooks/useAuth';
import { USER_PERMISSIONS } from '../users.types';

export function useUserPermissions() {
  const { user, hasRole, hasPermission } = useAuth();

  const isAdmin = useMemo(
    () => user?.isAdministrator || hasRole('Administrator'),
    [user?.isAdministrator, hasRole]
  );

  const canView = useMemo(
    () => isAdmin || hasPermission(USER_PERMISSIONS.VIEW),
    [isAdmin, hasPermission]
  );

  const canCreate = useMemo(
    () => isAdmin || hasPermission(USER_PERMISSIONS.CREATE),
    [isAdmin, hasPermission]
  );

  const canEdit = useMemo(
    () => isAdmin || hasPermission(USER_PERMISSIONS.EDIT),
    [isAdmin, hasPermission]
  );

  const canDelete = useMemo(
    () => isAdmin || hasPermission(USER_PERMISSIONS.DELETE),
    [isAdmin, hasPermission]
  );

  const canManageRoles = useMemo(
    () => isAdmin || hasPermission(USER_PERMISSIONS.MANAGE_ROLES),
    [isAdmin, hasPermission]
  );

  const canManagePermissions = useMemo(
    () => isAdmin || hasPermission(USER_PERMISSIONS.MANAGE_PERMISSIONS),
    [isAdmin, hasPermission]
  );

  return {
    isAdmin,
    canView,
    canCreate,
    canEdit,
    canDelete,
    canManageRoles,
    canManagePermissions,
  };
}

export default useUserPermissions;
