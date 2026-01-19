import { useEffect } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Card } from 'primereact/card';
import { Skeleton } from 'primereact/skeleton';
import { Message } from 'primereact/message';
import { TabView, TabPanel } from 'primereact/tabview';
import { Divider } from 'primereact/divider';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  loadUserRequest,
  clearSelectedUser,
  selectSelectedUser,
  selectUsersLoadingState,
} from '../usersSlice';
import { useUserPermissions } from '../hooks/useUserPermissions';
import { UserRolesManager } from './UserRolesManager';
import { UserPermissionsManager } from './UserPermissionsManager';
import { PageLayout } from '../../../components/layout/PageLayout';

export function UserDetail() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();

  const selectedUser = useAppSelector(selectSelectedUser);
  const loadingState = useAppSelector(selectUsersLoadingState);

  const { canEdit, canManageRoles, canManagePermissions } = useUserPermissions();

  useEffect(() => {
    if (id) {
      dispatch(loadUserRequest(id));
    }
    return () => {
      dispatch(clearSelectedUser());
    };
  }, [dispatch, id]);

  const loadingContent = (
    <Card>
      <div className="flex flex-column gap-3">
        <Skeleton width="200px" height="2rem" />
        <Skeleton width="100%" height="1.5rem" />
        <Skeleton width="100%" height="1.5rem" />
        <Divider />
        <Skeleton height="300px" />
      </div>
    </Card>
  );

  if (!selectedUser && loadingState === 'completed') {
    return (
      <PageLayout
        title="Usuario nao encontrado"
        breadcrumb={[
          { label: 'Cadastros' },
          { label: 'Usuarios', path: '/users' },
          { label: 'Nao encontrado' },
        ]}
        actions={[
          {
            label: 'Voltar',
            icon: 'pi pi-arrow-left',
            severity: 'secondary',
            onClick: () => navigate('/users'),
          },
        ]}
      >
        <Message severity="error" text="Usuario nao encontrado" className="w-full" />
      </PageLayout>
    );
  }

  if (!selectedUser) {
    return (
      <PageLayout
        title="Carregando..."
        breadcrumb={[
          { label: 'Cadastros' },
          { label: 'Usuarios', path: '/users' },
          { label: 'Detalhes' },
        ]}
        loading={true}
        loadingContent={loadingContent}
      >
        {null}
      </PageLayout>
    );
  }

  return (
    <PageLayout
      title={selectedUser.fullName || 'Detalhes do Usuario'}
      subtitle={selectedUser.email}
      breadcrumb={[
        { label: 'Cadastros' },
        { label: 'Usuarios', path: '/users' },
        { label: selectedUser.fullName || 'Detalhes' },
      ]}
      actions={[
        {
          label: 'Editar',
          icon: 'pi pi-pencil',
          severity: 'warning',
          onClick: () => navigate(`/users/${id}/edit`),
          visible: canEdit,
        },
        {
          label: 'Voltar',
          icon: 'pi pi-arrow-left',
          severity: 'secondary',
          onClick: () => navigate('/users'),
        },
      ]}
      loading={loadingState === 'pending'}
      loadingContent={loadingContent}
    >
      <Card>
        <TabView>
          <TabPanel header="Informacoes">
            <div className="grid">
              <div className="col-12 md:col-6">
                <div className="flex flex-column gap-2 mb-3">
                  <label className="font-semibold text-500">ID</label>
                  <span>{selectedUser.id}</span>
                </div>
              </div>
              <div className="col-12 md:col-6">
                <div className="flex flex-column gap-2 mb-3">
                  <label className="font-semibold text-500">Email</label>
                  <span>{selectedUser.email}</span>
                </div>
              </div>
              <div className="col-12 md:col-6">
                <div className="flex flex-column gap-2 mb-3">
                  <label className="font-semibold text-500">Nome Completo</label>
                  <span>{selectedUser.fullName}</span>
                </div>
              </div>
            </div>
          </TabPanel>

          {(canManageRoles || (selectedUser.roles && selectedUser.roles.length > 0)) && (
            <TabPanel header="Roles">
              <UserRolesManager user={selectedUser} />
            </TabPanel>
          )}

          {(canManagePermissions || (selectedUser.permissions && selectedUser.permissions.length > 0)) && (
            <TabPanel header="Permissoes">
              <UserPermissionsManager user={selectedUser} />
            </TabPanel>
          )}
        </TabView>
      </Card>
    </PageLayout>
  );
}

export default UserDetail;
