import { useEffect, useRef, useMemo } from 'react';
import { PickList, type PickListChangeEvent } from 'primereact/picklist';
import { Toast } from 'primereact/toast';
import { Skeleton } from 'primereact/skeleton';
import { Accordion, AccordionTab } from 'primereact/accordion';
import { Checkbox } from 'primereact/checkbox';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  loadPermissionsRequest,
  addUserPermissionRequest,
  removeUserPermissionRequest,
  resetSaveState,
  selectAvailablePermissions,
  selectPermissionsState,
  selectUsersSaveState,
  selectUsersError,
} from '../usersSlice';
import { useUserPermissions } from '../hooks/useUserPermissions';
import type { User, PermissionDefinition } from '../users.types';

interface UserPermissionsManagerProps {
  user: User;
}

interface GroupedPermissions {
  [module: string]: PermissionDefinition[];
}

export function UserPermissionsManager({ user }: UserPermissionsManagerProps) {
  const dispatch = useAppDispatch();
  const toast = useRef<Toast>(null);

  const availablePermissions = useAppSelector(selectAvailablePermissions);
  const permissionsState = useAppSelector(selectPermissionsState);
  const saveState = useAppSelector(selectUsersSaveState);
  const error = useAppSelector(selectUsersError);

  const { canManagePermissions } = useUserPermissions();

  const userPermissions = user.permissions || [];

  useEffect(() => {
    dispatch(loadPermissionsRequest());
  }, [dispatch]);

  useEffect(() => {
    if (saveState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: 'Permissoes atualizadas com sucesso',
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

  // Group permissions by module
  const groupedPermissions = useMemo(() => {
    return availablePermissions.reduce<GroupedPermissions>((acc, perm) => {
      const module = perm.module || 'Outros';
      if (!acc[module]) {
        acc[module] = [];
      }
      acc[module].push(perm);
      return acc;
    }, {});
  }, [availablePermissions]);

  const handlePermissionChange = (permissionKey: string, checked: boolean) => {
    if (!user.id) return;

    if (checked) {
      dispatch(addUserPermissionRequest({ userId: user.id, permission: permissionKey }));
    } else {
      dispatch(removeUserPermissionRequest({ userId: user.id, permission: permissionKey }));
    }
  };

  if (permissionsState === 'pending') {
    return (
      <div className="flex flex-column gap-3">
        <Skeleton height="300px" />
      </div>
    );
  }

  if (!canManagePermissions) {
    return (
      <div className="flex flex-column gap-2">
        <h4 className="m-0">Permissoes Atribuidas</h4>
        {userPermissions.length === 0 ? (
          <p className="text-500">Nenhuma permissao atribuida diretamente</p>
        ) : (
          <Accordion multiple>
            {Object.entries(groupedPermissions).map(([module, permissions]) => {
              const modulePermissions = permissions.filter(
                (p) => p.key && userPermissions.includes(p.key)
              );
              if (modulePermissions.length === 0) return null;
              return (
                <AccordionTab key={module} header={`${module} (${modulePermissions.length})`}>
                  <ul className="list-none p-0 m-0">
                    {modulePermissions.map((perm) => (
                      <li key={perm.key} className="p-2 border-round surface-100 mb-1">
                        <strong>{perm.action}</strong>
                        {perm.description && (
                          <p className="text-500 text-sm m-0 mt-1">{perm.description}</p>
                        )}
                      </li>
                    ))}
                  </ul>
                </AccordionTab>
              );
            })}
          </Accordion>
        )}
      </div>
    );
  }

  return (
    <div className="flex flex-column gap-3">
      <Toast ref={toast} />
      <h4 className="m-0">Gerenciar Permissoes</h4>
      <Accordion multiple>
        {Object.entries(groupedPermissions).map(([module, permissions]) => (
          <AccordionTab
            key={module}
            header={
              <span>
                {module}{' '}
                <span className="text-500">
                  ({permissions.filter((p) => p.key && userPermissions.includes(p.key)).length}/
                  {permissions.length})
                </span>
              </span>
            }
          >
            <div className="flex flex-column gap-2">
              {permissions.map((perm) => {
                const isChecked = perm.key ? userPermissions.includes(perm.key) : false;
                return (
                  <div
                    key={perm.key}
                    className="flex align-items-start gap-2 p-2 border-round surface-50 hover:surface-100"
                  >
                    <Checkbox
                      inputId={perm.key}
                      checked={isChecked}
                      onChange={(e) =>
                        perm.key && handlePermissionChange(perm.key, e.checked ?? false)
                      }
                      disabled={saveState === 'pending'}
                    />
                    <div className="flex flex-column">
                      <label htmlFor={perm.key} className="cursor-pointer font-medium">
                        {perm.action}
                      </label>
                      {perm.description && (
                        <small className="text-500">{perm.description}</small>
                      )}
                    </div>
                  </div>
                );
              })}
            </div>
          </AccordionTab>
        ))}
      </Accordion>
    </div>
  );
}

export default UserPermissionsManager;
