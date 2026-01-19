import { useEffect, useRef } from 'react';
import { PickList, type PickListChangeEvent } from 'primereact/picklist';
import { Toast } from 'primereact/toast';
import { Skeleton } from 'primereact/skeleton';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  loadRolesRequest,
  addUserRoleRequest,
  removeUserRoleRequest,
  resetSaveState,
  selectAvailableRoles,
  selectRolesState,
  selectUsersSaveState,
  selectUsersError,
} from '../usersSlice';
import { useUserPermissions } from '../hooks/useUserPermissions';
import type { User } from '../users.types';

interface UserRolesManagerProps {
  user: User;
}

export function UserRolesManager({ user }: UserRolesManagerProps) {
  const dispatch = useAppDispatch();
  const toast = useRef<Toast>(null);

  const availableRoles = useAppSelector(selectAvailableRoles);
  const rolesState = useAppSelector(selectRolesState);
  const saveState = useAppSelector(selectUsersSaveState);
  const error = useAppSelector(selectUsersError);

  const { canManageRoles } = useUserPermissions();

  const userRoles = user.roles || [];
  const unassignedRoles = availableRoles.filter((role) => !userRoles.includes(role));

  useEffect(() => {
    dispatch(loadRolesRequest());
  }, [dispatch]);

  useEffect(() => {
    if (saveState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: 'Roles atualizadas com sucesso',
        life: 3000,
      });
      dispatch(resetSaveState());
    } else if (saveState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetSaveState());
    }
  }, [saveState, error, dispatch]);

  const handleChange = (event: PickListChangeEvent) => {
    const newSource = event.source as string[];
    const newTarget = event.target as string[];

    // Find added roles
    const addedRoles = newTarget.filter((role) => !userRoles.includes(role));
    // Find removed roles
    const removedRoles = userRoles.filter((role) => !newTarget.includes(role));

    // Dispatch actions for each change
    addedRoles.forEach((role) => {
      if (user.id) {
        dispatch(addUserRoleRequest({ userId: user.id, role }));
      }
    });

    removedRoles.forEach((role) => {
      if (user.id) {
        dispatch(removeUserRoleRequest({ userId: user.id, role }));
      }
    });
  };

  const itemTemplate = (item: string) => {
    return <span>{item}</span>;
  };

  if (rolesState === 'pending') {
    return (
      <div className="flex flex-column gap-3">
        <Skeleton height="300px" />
      </div>
    );
  }

  if (!canManageRoles) {
    return (
      <div className="flex flex-column gap-2">
        <h4 className="m-0">Roles Atribuidas</h4>
        {userRoles.length === 0 ? (
          <p className="text-500">Nenhuma role atribuida</p>
        ) : (
          <ul className="list-none p-0 m-0">
            {userRoles.map((role) => (
              <li key={role} className="p-2 border-round surface-100 mb-1">
                {role}
              </li>
            ))}
          </ul>
        )}
      </div>
    );
  }

  return (
    <div className="flex flex-column gap-3">
      <Toast ref={toast} />
      <h4 className="m-0">Gerenciar Roles</h4>
      <PickList
        source={unassignedRoles}
        target={userRoles}
        onChange={handleChange}
        itemTemplate={itemTemplate}
        sourceHeader="Roles Disponiveis"
        targetHeader="Roles Atribuidas"
        sourceStyle={{ height: '250px' }}
        targetStyle={{ height: '250px' }}
        showSourceControls={false}
        showTargetControls={false}
        disabled={saveState === 'pending'}
      />
    </div>
  );
}

export default UserRolesManager;
