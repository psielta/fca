import { Tag } from 'primereact/tag';
import { TodoPriority, PRIORITY_LABELS, PRIORITY_COLORS } from '../todos.types';

interface TodoPriorityBadgeProps {
  priority: TodoPriority;
  className?: string;
}

export function TodoPriorityBadge({ priority, className }: TodoPriorityBadgeProps) {
  const label = PRIORITY_LABELS[priority] || 'Desconhecida';
  const severity = PRIORITY_COLORS[priority] || 'info';

  return <Tag value={label} severity={severity} className={className} />;
}

export default TodoPriorityBadge;
