import { useEffect } from 'react';
import { useForm, Controller } from 'react-hook-form';
import { zodResolver } from '@hookform/resolvers/zod';
import { Dialog } from 'primereact/dialog';
import { InputText } from 'primereact/inputtext';
import { InputTextarea } from 'primereact/inputtextarea';
import { Calendar } from 'primereact/calendar';
import { Dropdown } from 'primereact/dropdown';
import { Button } from 'primereact/button';
import {
  createTodoItemSchema,
  updateTodoItemSchema,
  type CreateTodoItemFormData,
  type UpdateTodoItemFormData,
} from '../todos.schemas';
import { TodoPriority, PRIORITY_LABELS } from '../todos.types';
import type { TodoItem } from '../todos.types';

interface TodoItemFormProps {
  visible: boolean;
  onHide: () => void;
  onSubmit: (data: CreateTodoItemFormData | UpdateTodoItemFormData) => void;
  todoItem?: TodoItem | null;
  loading?: boolean;
}

const priorityOptions = [
  { label: PRIORITY_LABELS[TodoPriority._0], value: TodoPriority._0 },
  { label: PRIORITY_LABELS[TodoPriority._1], value: TodoPriority._1 },
  { label: PRIORITY_LABELS[TodoPriority._2], value: TodoPriority._2 },
  { label: PRIORITY_LABELS[TodoPriority._3], value: TodoPriority._3 },
];

export function TodoItemForm({
  visible,
  onHide,
  onSubmit,
  todoItem,
  loading = false,
}: TodoItemFormProps) {
  const isEditing = !!todoItem;

  const {
    control,
    handleSubmit,
    reset,
    formState: { errors },
  } = useForm<CreateTodoItemFormData | UpdateTodoItemFormData>({
    resolver: zodResolver(isEditing ? updateTodoItemSchema : createTodoItemSchema),
    defaultValues: {
      title: '',
      description: '',
      dueDate: null,
      priority: TodoPriority._0,
    },
  });

  useEffect(() => {
    if (visible) {
      if (todoItem) {
        reset({
          title: todoItem.title || '',
          description: todoItem.description || '',
          dueDate: todoItem.dueDate ? new Date(todoItem.dueDate) : null,
          priority: todoItem.priority ?? TodoPriority._0,
        });
      } else {
        reset({
          title: '',
          description: '',
          dueDate: null,
          priority: TodoPriority._0,
        });
      }
    }
  }, [visible, todoItem, reset]);

  const handleFormSubmit = (data: CreateTodoItemFormData | UpdateTodoItemFormData) => {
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
      header={isEditing ? 'Editar Tarefa' : 'Nova Tarefa'}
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
                placeholder="Digite o titulo da tarefa"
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
                rows={3}
                className={`w-full ${errors.description ? 'p-invalid' : ''}`}
                disabled={loading}
              />
            )}
          />
          {errors.description && <small className="p-error">{errors.description.message}</small>}
        </div>

        <div className="grid">
          <div className="col-6">
            <div className="flex flex-column gap-2">
              <label htmlFor="priority" className="font-medium">
                Prioridade *
              </label>
              <Controller
                name="priority"
                control={control}
                render={({ field }) => (
                  <Dropdown
                    id="priority"
                    {...field}
                    options={priorityOptions}
                    placeholder="Selecione a prioridade"
                    className={`w-full ${errors.priority ? 'p-invalid' : ''}`}
                    disabled={loading}
                  />
                )}
              />
              {errors.priority && <small className="p-error">{errors.priority.message}</small>}
            </div>
          </div>

          <div className="col-6">
            <div className="flex flex-column gap-2">
              <label htmlFor="dueDate" className="font-medium">
                Data de Vencimento
              </label>
              <Controller
                name="dueDate"
                control={control}
                render={({ field }) => (
                  <Calendar
                    id="dueDate"
                    value={field.value}
                    onChange={(e) => field.onChange(e.value)}
                    dateFormat="dd/mm/yy"
                    placeholder="Selecione (opcional)"
                    showIcon
                    showButtonBar
                    className={`w-full ${errors.dueDate ? 'p-invalid' : ''}`}
                    disabled={loading}
                    minDate={new Date()}
                  />
                )}
              />
              {errors.dueDate && <small className="p-error">{errors.dueDate.message}</small>}
            </div>
          </div>
        </div>
      </form>
    </Dialog>
  );
}

export default TodoItemForm;
