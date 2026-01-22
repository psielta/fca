import { useMemo } from 'react';
import { useAuth } from '../../../hooks/useAuth';
import { TODO_LIST_PERMISSIONS, TODO_ITEM_PERMISSIONS } from '../todos.types';

export function useTodoPermissions() {
  const { user, hasRole, hasPermission } = useAuth();

  const isAdmin = useMemo(
    () => user?.isAdministrator || hasRole('Administrator'),
    [user?.isAdministrator, hasRole]
  );

  // TodoLists permissions
  const canViewLists = useMemo(
    () => isAdmin || hasPermission(TODO_LIST_PERMISSIONS.VIEW),
    [isAdmin, hasPermission]
  );

  const canCreateLists = useMemo(
    () => isAdmin || hasPermission(TODO_LIST_PERMISSIONS.CREATE),
    [isAdmin, hasPermission]
  );

  const canEditLists = useMemo(
    () => isAdmin || hasPermission(TODO_LIST_PERMISSIONS.EDIT),
    [isAdmin, hasPermission]
  );

  const canDeleteLists = useMemo(
    () => isAdmin || hasPermission(TODO_LIST_PERMISSIONS.DELETE),
    [isAdmin, hasPermission]
  );

  // TodoItems permissions
  const canViewItems = useMemo(
    () => isAdmin || hasPermission(TODO_ITEM_PERMISSIONS.VIEW),
    [isAdmin, hasPermission]
  );

  const canCreateItems = useMemo(
    () => isAdmin || hasPermission(TODO_ITEM_PERMISSIONS.CREATE),
    [isAdmin, hasPermission]
  );

  const canEditItems = useMemo(
    () => isAdmin || hasPermission(TODO_ITEM_PERMISSIONS.EDIT),
    [isAdmin, hasPermission]
  );

  const canDeleteItems = useMemo(
    () => isAdmin || hasPermission(TODO_ITEM_PERMISSIONS.DELETE),
    [isAdmin, hasPermission]
  );

  const canCompleteItems = useMemo(
    () => isAdmin || hasPermission(TODO_ITEM_PERMISSIONS.COMPLETE),
    [isAdmin, hasPermission]
  );

  return {
    isAdmin,
    // Lists
    canViewLists,
    canCreateLists,
    canEditLists,
    canDeleteLists,
    // Items
    canViewItems,
    canCreateItems,
    canEditItems,
    canDeleteItems,
    canCompleteItems,
  };
}

export default useTodoPermissions;
