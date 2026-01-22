import { useEffect, useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { DataTable } from 'primereact/datatable';
import { Column } from 'primereact/column';
import { Button } from 'primereact/button';
import { Tag } from 'primereact/tag';
import { Skeleton } from 'primereact/skeleton';
import { Toast } from 'primereact/toast';
import { ConfirmDialog, confirmDialog } from 'primereact/confirmdialog';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  loadUsersRequest,
  deleteUserRequest,
  resetDeleteState,
  selectUsers,
  selectUsersLoadingState,
  selectUsersDeleteState,
  selectUsersError,
} from '../usersSlice';
import { useUserPermissions } from '../hooks/useUserPermissions';
import { PageLayout } from '../../../components/layout/PageLayout';
import type { UserSummary } from '../users.types';

export function UserList() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const toast = useRef<Toast>(null);

  const users = useAppSelector(selectUsers);
  const loadingState = useAppSelector(selectUsersLoadingState);
  const deleteState = useAppSelector(selectUsersDeleteState);
  const error = useAppSelector(selectUsersError);

  const { canCreate, canEdit, canDelete, canView } = useUserPermissions();

  useEffect(() => {
    dispatch(loadUsersRequest());
  }, [dispatch]);

  useEffect(() => {
    if (deleteState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: 'Usuario excluido com sucesso',
        life: 3000,
      });
      dispatch(resetDeleteState());
    } else if (deleteState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetDeleteState());
    }
  }, [deleteState, error, dispatch]);

  const handleDelete = (user: UserSummary) => {
    confirmDialog({
      message: `Deseja realmente excluir o usuario "${user.fullName}"?`,
      header: 'Confirmar Exclusao',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Sim',
      rejectLabel: 'Nao',
      acceptClassName: 'p-button-danger',
      accept: () => {
        if (user.id) {
          dispatch(deleteUserRequest(user.id));
        }
      },
    });
  };

  const rolesTemplate = (rowData: UserSummary) => {
    if (!rowData.roles || rowData.roles.length === 0) {
      return <span className="text-500">Sem roles</span>;
    }
    return (
      <div className="flex flex-wrap gap-1">
        {rowData.roles.map((role) => (
          <Tag key={role} value={role} severity="info" />
        ))}
      </div>
    );
  };

  const actionsTemplate = (rowData: UserSummary) => {
    return (
      <div className="flex gap-2">
        {canView && (
          <Button
            icon="pi pi-eye"
            rounded
            text
            severity="info"
            tooltip="Ver detalhes"
            tooltipOptions={{ position: 'top' }}
            onClick={() => navigate(`/users/${rowData.id}`)}
          />
        )}
        {canEdit && (
          <Button
            icon="pi pi-pencil"
            rounded
            text
            severity="warning"
            tooltip="Editar"
            tooltipOptions={{ position: 'top' }}
            onClick={() => navigate(`/users/${rowData.id}/edit`)}
          />
        )}
        {canDelete && (
          <Button
            icon="pi pi-trash"
            rounded
            text
            severity="danger"
            tooltip="Excluir"
            tooltipOptions={{ position: 'top' }}
            onClick={() => handleDelete(rowData)}
            loading={deleteState === 'pending'}
          />
        )}
      </div>
    );
  };

  const loadingContent = (
    <div>
      <Skeleton height="400px" />
    </div>
  );

  return (
    <PageLayout
      title="Usuarios"
      subtitle="Gerencie os usuarios do sistema"
      breadcrumb={[
        { label: 'Cadastros' },
        { label: 'Usuarios' },
      ]}
      actions={[
        {
          label: 'Novo Usuario',
          icon: 'pi pi-plus',
          onClick: () => navigate('/users/new'),
          visible: canCreate,
        },
      ]}
      loading={loadingState === 'pending'}
      loadingContent={loadingContent}
    >
      <Toast ref={toast} />
      <ConfirmDialog />

      <DataTable
        value={users}
        paginator
        rows={10}
        rowsPerPageOptions={[5, 10, 25, 50]}
        emptyMessage="Nenhum usuario encontrado"
        stripedRows
        showGridlines
        className="p-datatable-sm"
      >
        <Column field="fullName" header="Nome" sortable />
        <Column field="email" header="Email" sortable />
        <Column
          field="roles"
          header="Roles"
          body={rolesTemplate}
          style={{ width: '25%' }}
        />
        <Column
          header="Acoes"
          body={actionsTemplate}
          style={{ width: '150px' }}
          frozen
          alignFrozen="right"
        />
      </DataTable>
    </PageLayout>
  );
}

export default UserList;
