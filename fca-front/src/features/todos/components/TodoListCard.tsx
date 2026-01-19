import { Card } from 'primereact/card';
import { Button } from 'primereact/button';
import { ProgressBar } from 'primereact/progressbar';
import type { TodoList } from '../todos.types';

interface TodoListCardProps {
  todoList: TodoList;
  onView: (todoList: TodoList) => void;
  onEdit?: (todoList: TodoList) => void;
  onDelete?: (todoList: TodoList) => void;
  canEdit?: boolean;
  canDelete?: boolean;
  deleteLoading?: boolean;
}

export function TodoListCard({
  todoList,
  onView,
  onEdit,
  onDelete,
  canEdit = false,
  canDelete = false,
  deleteLoading = false,
}: TodoListCardProps) {
  const itemCount = todoList.itemCount || 0;
  const completedCount = todoList.completedItemCount || 0;
  const progressPercent = itemCount > 0 ? Math.round((completedCount / itemCount) * 100) : 0;

  const header = (
    <div className="flex justify-content-between align-items-center px-3 pt-3">
      <span className="text-500 text-sm">
        {completedCount}/{itemCount} tarefas
      </span>
      <div className="flex gap-1">
        {canEdit && onEdit && (
          <Button
            icon="pi pi-pencil"
            rounded
            text
            severity="secondary"
            size="small"
            tooltip="Editar"
            tooltipOptions={{ position: 'top' }}
            onClick={(e) => {
              e.stopPropagation();
              onEdit(todoList);
            }}
          />
        )}
        {canDelete && onDelete && (
          <Button
            icon="pi pi-trash"
            rounded
            text
            severity="danger"
            size="small"
            tooltip="Excluir"
            tooltipOptions={{ position: 'top' }}
            loading={deleteLoading}
            onClick={(e) => {
              e.stopPropagation();
              onDelete(todoList);
            }}
          />
        )}
      </div>
    </div>
  );

  return (
    <Card
      header={header}
      className="cursor-pointer hover:surface-100 transition-colors transition-duration-150"
      onClick={() => onView(todoList)}
    >
      <div className="flex flex-column gap-2">
        <h3 className="m-0 text-lg font-semibold text-900">{todoList.title}</h3>
        {todoList.description && (
          <p className="m-0 text-500 text-sm line-clamp-2">{todoList.description}</p>
        )}
        <div className="mt-2">
          <ProgressBar
            value={progressPercent}
            showValue={false}
            style={{ height: '6px' }}
            color={progressPercent === 100 ? 'var(--green-500)' : undefined}
          />
          <span className="text-xs text-500 mt-1 block">
            {progressPercent}% concluido
          </span>
        </div>
      </div>
    </Card>
  );
}

export default TodoListCard;
