import { useEffect, useRef } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { useForm, Controller } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { InputText } from 'primereact/inputtext';
import { Password } from 'primereact/password';
import { Button } from 'primereact/button';
import { Card } from 'primereact/card';
import { Toast } from 'primereact/toast';
import { Skeleton } from 'primereact/skeleton';
import { Message } from 'primereact/message';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  createUserRequest,
  updateUserRequest,
  loadUserRequest,
  clearSelectedUser,
  resetSaveState,
  selectSelectedUser,
  selectUsersLoadingState,
  selectUsersSaveState,
  selectUsersError,
} from '../usersSlice';
import {
  createUserSchema,
  updateUserSchema,
  type CreateUserFormData,
  type UpdateUserFormData,
} from '../users.schemas';
import { PageLayout } from '../../../components/layout/PageLayout';

export function UserForm() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { id } = useParams<{ id: string }>();
  const toast = useRef<Toast>(null);

  const selectedUser = useAppSelector(selectSelectedUser);
  const loadingState = useAppSelector(selectUsersLoadingState);
  const saveState = useAppSelector(selectUsersSaveState);
  const error = useAppSelector(selectUsersError);

  const isEditing = !!id;

  // Form for creating new user
  const createForm = useForm<CreateUserFormData>({
    resolver: zodResolver(createUserSchema),
    defaultValues: {
      email: '',
      password: '',
      fullName: '',
    },
  });

  // Form for editing existing user
  const editForm = useForm<UpdateUserFormData>({
    resolver: zodResolver(updateUserSchema),
    defaultValues: {
      fullName: '',
    },
  });

  useEffect(() => {
    if (isEditing && id) {
      dispatch(loadUserRequest(id));
    }
    return () => {
      dispatch(clearSelectedUser());
      dispatch(resetSaveState());
    };
  }, [dispatch, id, isEditing]);

  useEffect(() => {
    if (isEditing && selectedUser) {
      editForm.reset({
        fullName: selectedUser.fullName || '',
      });
    }
  }, [isEditing, selectedUser, editForm]);

  useEffect(() => {
    if (saveState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: isEditing ? 'Usuario atualizado com sucesso' : 'Usuario criado com sucesso',
        life: 3000,
      });
      setTimeout(() => {
        navigate('/users');
      }, 1000);
    } else if (saveState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetSaveState());
    }
  }, [saveState, error, isEditing, navigate, dispatch]);

  const onCreateSubmit = (data: CreateUserFormData) => {
    dispatch(createUserRequest(data));
  };

  const onEditSubmit = (data: UpdateUserFormData) => {
    if (id) {
      dispatch(
        updateUserRequest({
          id,
          data: {
            id,
            fullName: data.fullName,
          },
        })
      );
    }
  };

  const isLoading = loadingState === 'pending';
  const isSaving = saveState === 'pending';

  const loadingContent = (
    <Card>
      <div className="flex flex-column gap-3">
        <Skeleton width="100%" height="2.5rem" />
        <Skeleton width="100%" height="2.5rem" />
        <Skeleton width="150px" height="2.5rem" />
      </div>
    </Card>
  );

  if (isEditing && !selectedUser && loadingState === 'completed') {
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

  return (
    <PageLayout
      title={isEditing ? 'Editar Usuario' : 'Novo Usuario'}
      subtitle={isEditing ? `Editando: ${selectedUser?.fullName || ''}` : 'Preencha os dados do novo usuario'}
      breadcrumb={[
        { label: 'Cadastros' },
        { label: 'Usuarios', path: '/users' },
        { label: isEditing ? 'Editar' : 'Novo' },
      ]}
      loading={isEditing && isLoading}
      loadingContent={loadingContent}
    >
      <Toast ref={toast} />

      <Card>
        {isEditing ? (
          // Edit form
          <form onSubmit={editForm.handleSubmit(onEditSubmit)} className="flex flex-column gap-3">
            <div className="flex flex-column gap-2">
              <label htmlFor="email">Email</label>
              <InputText
                id="email"
                value={selectedUser?.email || ''}
                disabled
                className="w-full"
              />
              <small className="text-500">O email nao pode ser alterado</small>
            </div>

            <div className="flex flex-column gap-2">
              <label htmlFor="fullName">Nome Completo</label>
              <Controller
                name="fullName"
                control={editForm.control}
                render={({ field }) => (
                  <InputText
                    id="fullName"
                    {...field}
                    className={`w-full ${editForm.formState.errors.fullName ? 'p-invalid' : ''}`}
                    disabled={isSaving}
                  />
                )}
              />
              {editForm.formState.errors.fullName && (
                <small className="p-error">{editForm.formState.errors.fullName.message}</small>
              )}
            </div>

            <div className="flex gap-2 mt-3">
              <Button
                type="submit"
                label={isSaving ? 'Salvando...' : 'Salvar'}
                icon={isSaving ? 'pi pi-spinner pi-spin' : 'pi pi-check'}
                disabled={isSaving}
              />
              <Button
                type="button"
                label="Cancelar"
                icon="pi pi-times"
                severity="secondary"
                onClick={() => navigate('/users')}
                disabled={isSaving}
              />
            </div>
          </form>
        ) : (
          // Create form
          <form onSubmit={createForm.handleSubmit(onCreateSubmit)} className="flex flex-column gap-3">
            <div className="flex flex-column gap-2">
              <label htmlFor="email">Email</label>
              <Controller
                name="email"
                control={createForm.control}
                render={({ field }) => (
                  <InputText
                    id="email"
                    {...field}
                    placeholder="usuario@email.com"
                    className={`w-full ${createForm.formState.errors.email ? 'p-invalid' : ''}`}
                    disabled={isSaving}
                  />
                )}
              />
              {createForm.formState.errors.email && (
                <small className="p-error">{createForm.formState.errors.email.message}</small>
              )}
            </div>

            <div className="flex flex-column gap-2">
              <label htmlFor="fullName">Nome Completo</label>
              <Controller
                name="fullName"
                control={createForm.control}
                render={({ field }) => (
                  <InputText
                    id="fullName"
                    {...field}
                    placeholder="Nome do usuario"
                    className={`w-full ${createForm.formState.errors.fullName ? 'p-invalid' : ''}`}
                    disabled={isSaving}
                  />
                )}
              />
              {createForm.formState.errors.fullName && (
                <small className="p-error">{createForm.formState.errors.fullName.message}</small>
              )}
            </div>

            <div className="flex flex-column gap-2">
              <label htmlFor="password">Senha</label>
              <Controller
                name="password"
                control={createForm.control}
                render={({ field }) => (
                  <Password
                    id="password"
                    {...field}
                    placeholder="Senha do usuario"
                    toggleMask
                    className={`w-full ${createForm.formState.errors.password ? 'p-invalid' : ''}`}
                    disabled={isSaving}
                    inputClassName="w-full"
                    pt={{ root: { className: 'w-full' } }}
                    promptLabel="Digite uma senha"
                    weakLabel="Fraca"
                    mediumLabel="Media"
                    strongLabel="Forte"
                  />
                )}
              />
              {createForm.formState.errors.password && (
                <small className="p-error">{createForm.formState.errors.password.message}</small>
              )}
              <small className="text-500">
                Minimo 8 caracteres, com maiuscula, minuscula e numero
              </small>
            </div>

            <div className="flex gap-2 mt-3">
              <Button
                type="submit"
                label={isSaving ? 'Criando...' : 'Criar Usuario'}
                icon={isSaving ? 'pi pi-spinner pi-spin' : 'pi pi-check'}
                disabled={isSaving}
              />
              <Button
                type="button"
                label="Cancelar"
                icon="pi pi-times"
                severity="secondary"
                onClick={() => navigate('/users')}
                disabled={isSaving}
              />
            </div>
          </form>
        )}
      </Card>
    </PageLayout>
  );
}

export default UserForm;
