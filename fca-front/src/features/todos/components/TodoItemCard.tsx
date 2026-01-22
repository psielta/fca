import { Card } from 'primereact/card';
import { Button } from 'primereact/button';
import { Checkbox } from 'primereact/checkbox';
import { TodoPriorityBadge } from './TodoPriorityBadge';
import type { TodoItem } from '../todos.types';

interface TodoItemCardProps {
  todoItem: TodoItem;
  onComplete?: (todoItem: TodoItem) => void;
  onIncomplete?: (todoItem: TodoItem) => void;
  onEdit?: (todoItem: TodoItem) => void;
  onDelete?: (todoItem: TodoItem) => void;
  canComplete?: boolean;
  canEdit?: boolean;
  canDelete?: boolean;
  completeLoading?: boolean;
  deleteLoading?: boolean;
}

export function TodoItemCard({
  todoItem,
  onComplete,
  onIncomplete,
  onEdit,
  onDelete,
  canComplete = false,
  canEdit = false,
  canDelete = false,
  completeLoading = false,
  deleteLoading = false,
}: TodoItemCardProps) {
  const isOverdue =
    todoItem.dueDate &&
    !todoItem.isCompleted &&
    new Date(todoItem.dueDate) < new Date();

  const formatDate = (date: Date | undefined) => {
    if (!date) return null;
    return new Intl.DateTimeFormat('pt-BR', {
      day: '2-digit',
      month: '2-digit',
      year: 'numeric',
    }).format(new Date(date));
  };

  return (
    <Card
      className={`mb-2 ${todoItem.isCompleted ? 'opacity-70' : ''}`}
      pt={{
        body: { className: 'py-2 px-3' },
        content: { className: 'p-0' },
      }}
    >
      <div className="flex align-items-start gap-3">
        {/* Checkbox for toggling completion */}
        {canComplete && (
          <div className="pt-1">
            <Checkbox
              checked={todoItem.isCompleted || false}
              onChange={() => {
                if (todoItem.isCompleted) {
                  onIncomplete?.(todoItem);
                } else {
                  onComplete?.(todoItem);
                }
              }}
              disabled={completeLoading}
            />
          </div>
        )}
        {!canComplete && todoItem.isCompleted && (
          <div className="pt-1">
            <i className="pi pi-check-circle text-green-500 text-xl" />
          </div>
        )}

        {/* Content */}
        <div className="flex-grow-1 min-w-0">
          <div className="flex align-items-center gap-2 mb-1">
            <span
              className={`font-medium ${
                todoItem.isCompleted ? 'line-through text-500' : 'text-900'
              }`}
            >
              {todoItem.title}
            </span>
            {todoItem.priority !== undefined && (
              <TodoPriorityBadge priority={todoItem.priority} />
            )}
          </div>

          {todoItem.description && (
            <p
              className={`m-0 text-sm line-clamp-2 ${
                todoItem.isCompleted ? 'text-400' : 'text-500'
              }`}
            >
              {todoItem.description}
            </p>
          )}

          {todoItem.dueDate && (
            <div
              className={`flex align-items-center gap-1 mt-2 text-sm ${
                isOverdue ? 'text-red-500' : 'text-500'
              }`}
            >
              <i className={`pi ${isOverdue ? 'pi-exclamation-circle' : 'pi-calendar'}`} />
              <span>
                {isOverdue ? 'Atrasada: ' : 'Vencimento: '}
                {formatDate(todoItem.dueDate)}
              </span>
            </div>
          )}
        </div>

        {/* Actions */}
        <div className="flex gap-1 flex-shrink-0">
          {canEdit && !todoItem.isCompleted && (
            <Button
              icon="pi pi-pencil"
              rounded
              text
              severity="secondary"
              size="small"
              tooltip="Editar"
              tooltipOptions={{ position: 'top' }}
              onClick={() => onEdit?.(todoItem)}
            />
          )}
          {canDelete && (
            <Button
              icon="pi pi-trash"
              rounded
              text
              severity="danger"
              size="small"
              tooltip="Excluir"
              tooltipOptions={{ position: 'top' }}
              loading={deleteLoading}
              onClick={() => onDelete?.(todoItem)}
            />
          )}
        </div>
      </div>
    </Card>
  );
}

export default TodoItemCard;
