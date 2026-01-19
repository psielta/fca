import { useEffect } from 'react';
import { useForm, Controller } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Dialog } from 'primereact/dialog';
import { InputText } from 'primereact/inputtext';
import { InputTextarea } from 'primereact/inputtextarea';
import { Button } from 'primereact/button';
import {
  createTodoListSchema,
  updateTodoListSchema,
  type CreateTodoListFormData,
  type UpdateTodoListFormData,
} from '../todos.schemas';
import type { TodoList } from '../todos.types';

interface TodoListFormProps {
  visible: boolean;
  onHide: () => void;
  onSubmit: (data: CreateTodoListFormData | UpdateTodoListFormData) => void;
  todoList?: TodoList | null;
  loading?: boolean;
}

export function TodoListForm({
  visible,
  onHide,
  onSubmit,
  todoList,
  loading = false,
}: TodoListFormProps) {
  const isEditing = !!todoList;

  const {
    control,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateTodoListFormData | UpdateTodoListFormData>({
    resolver: zodResolver(isEditing ? updateTodoListSchema : createTodoListSchema),
    defaultValues: {
      title: '',
      description: '',
    },
  });

  useEffect(() => {
    if (visible) {
      if (todoList) {
        reset({
          title: todoList.title || '',
          description: todoList.description || '',
        });
      } else {
        reset({
          title: '',
          description: '',
        });
      }
    }
  }, [visible, todoList, reset]);

  const handleFormSubmit = (data: CreateTodoListFormData | UpdateTodoListFormData) => {
    onSubmit(data);
  };

  const footer = (
    <div className="flex justify-content-end gap-2">
      <Button
        label="Cancelar"
        icon="pi pi-times"
        severity="secondary"
        onClick={onHide}
        disabled={loading}
      />
      <Button
        label={loading ? 'Salvando...' : 'Salvar'}
        icon={loading ? 'pi pi-spinner pi-spin' : 'pi pi-check'}
        onClick={handleSubmit(handleFormSubmit)}
        disabled={loading}
      />
    </div>
  );

  return (
    <Dialog
      visible={visible}
      onHide={onHide}
      header={isEditing ? 'Editar Lista de Tarefas' : 'Nova Lista de Tarefas'}
      footer={footer}
      style={{ width: '500px' }}
      modal
      closable={!loading}
      closeOnEscape={!loading}
    >
      <form onSubmit={handleSubmit(handleFormSubmit)} className="flex flex-column gap-3 pt-2">
        <div className="flex flex-column gap-2">
          <label htmlFor="title" className="font-medium">
            Titulo *
          </label>
          <Controller
            name="title"
            control={control}
            render={({ field }) => (
              <InputText
                id="title"
                {...field}
                placeholder="Digite o titulo da lista"
                className={`w-full ${errors.title ? 'p-invalid' : ''}`}
                disabled={loading}
              />
            )}
          />
          {errors.title && <small className="p-error">{errors.title.message}</small>}
        </div>

        <div className="flex flex-column gap-2">
          <label htmlFor="description" className="font-medium">
            Descricao
          </label>
          <Controller
            name="description"
            control={control}
            render={({ field }) => (
              <InputTextarea
                id="description"
                {...field}
                value={field.value || ''}
                placeholder="Digite uma descricao (opcional)"
                rows={4}
                className={`w-full ${errors.description ? 'p-invalid' : ''}`}
                disabled={loading}
              />
            )}
          />
          {errors.description && <small className="p-error">{errors.description.message}</small>}
        </div>
      </form>
    </Dialog>
  );
}

export default TodoListForm;
