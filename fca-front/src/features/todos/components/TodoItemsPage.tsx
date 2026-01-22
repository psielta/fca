import { useEffect, useRef, useState } from 'react';
import { useNavigate, useParams } from 'react-router-dom';
import { Skeleton } from 'primereact/skeleton';
import { Toast } from 'primereact/toast';
import { ConfirmDialog, confirmDialog } from 'primereact/confirmdialog';
import { Paginator, type PaginatorPageChangeEvent } from 'primereact/paginator';
import { Dropdown } from 'primereact/dropdown';
import { Message } from 'primereact/message';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  loadTodoListRequest,
  loadTodoItemsRequest,
  createTodoItemRequest,
  updateTodoItemRequest,
  deleteTodoItemRequest,
  completeTodoItemRequest,
  incompleteTodoItemRequest,
  clearSelectedTodoList,
  clearTodoItems,
  resetTodoItemsSaveState,
  resetTodoItemsDeleteState,
  resetTodoItemsCompleteState,
  setItemsFilterCompleted,
  setItemsFilterPriority,
  selectSelectedTodoList,
  selectTodoItems,
  selectTodoListsLoadingState,
  selectTodoItemsLoadingState,
  selectTodoItemsSaveState,
  selectTodoItemsDeleteState,
  selectTodoItemsCompleteState,
  selectTodoItemsPage,
  selectTodoItemsTotalCount,
  selectItemsFilterCompleted,
  selectItemsFilterPriority,
  selectTodosError,
} from '../todosSlice';
import { useTodoPermissions } from '../hooks/useTodoPermissions';
import { PageLayout } from '../../../components/layout/PageLayout';
import { TodoItemCard } from './TodoItemCard';
import { TodoItemForm } from './TodoItemForm';
import {
  TodoPriority,
  PRIORITY_LABELS,
  type TodoItem,
  type CreateTodoItemInput,
  type UpdateTodoItemInput,
} from '../todos.types';
import type { CreateTodoItemFormData, UpdateTodoItemFormData } from '../todos.schemas';

const PAGE_SIZE = 10;

const statusFilterOptions = [
  { label: 'Todas', value: null },
  { label: 'Pendentes', value: false },
  { label: 'Concluidas', value: true },
];

const priorityFilterOptions = [
  { label: 'Todas', value: null },
  { label: PRIORITY_LABELS[TodoPriority._0], value: TodoPriority._0 },
  { label: PRIORITY_LABELS[TodoPriority._1], value: TodoPriority._1 },
  { label: PRIORITY_LABELS[TodoPriority._2], value: TodoPriority._2 },
  { label: PRIORITY_LABELS[TodoPriority._3], value: TodoPriority._3 },
];

export function TodoItemsPage() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const { listId } = useParams<{ listId: string }>();
  const toast = useRef<Toast>(null);

  const selectedList = useAppSelector(selectSelectedTodoList);
  const todoItems = useAppSelector(selectTodoItems);
  const listLoadingState = useAppSelector(selectTodoListsLoadingState);
  const itemsLoadingState = useAppSelector(selectTodoItemsLoadingState);
  const saveState = useAppSelector(selectTodoItemsSaveState);
  const deleteState = useAppSelector(selectTodoItemsDeleteState);
  const completeState = useAppSelector(selectTodoItemsCompleteState);
  const currentPage = useAppSelector(selectTodoItemsPage);
  const totalCount = useAppSelector(selectTodoItemsTotalCount);
  const filterCompleted = useAppSelector(selectItemsFilterCompleted);
  const filterPriority = useAppSelector(selectItemsFilterPriority);
  const error = useAppSelector(selectTodosError);

  const { canCreateItems, canEditItems, canDeleteItems, canCompleteItems } = useTodoPermissions();

  const [formVisible, setFormVisible] = useState(false);
  const [editingItem, setEditingItem] = useState<TodoItem | null>(null);

  // Load list and items on mount
  useEffect(() => {
    if (listId) {
      dispatch(loadTodoListRequest(listId));
      dispatch(loadTodoItemsRequest({ todoListId: listId, page: 1 }));
    }
    return () => {
      dispatch(clearSelectedTodoList());
      dispatch(clearTodoItems());
    };
  }, [dispatch, listId]);

  // Handle save state changes
  useEffect(() => {
    if (saveState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: editingItem ? 'Tarefa atualizada com sucesso' : 'Tarefa criada com sucesso',
        life: 3000,
      });
      setFormVisible(false);
      setEditingItem(null);
      dispatch(resetTodoItemsSaveState());
    } else if (saveState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetTodoItemsSaveState());
    }
  }, [saveState, error, editingItem, dispatch]);

  // Handle delete state changes
  useEffect(() => {
    if (deleteState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: 'Tarefa excluida com sucesso',
        life: 3000,
      });
      dispatch(resetTodoItemsDeleteState());
    } else if (deleteState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetTodoItemsDeleteState());
    }
  }, [deleteState, error, dispatch]);

  // Handle complete/incomplete state changes
  useEffect(() => {
    if (completeState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: 'Status da tarefa atualizado com sucesso',
        life: 3000,
      });
      dispatch(resetTodoItemsCompleteState());
    } else if (completeState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetTodoItemsCompleteState());
    }
  }, [completeState, error, dispatch]);

  const handleComplete = (todoItem: TodoItem) => {
    if (todoItem.id) {
      dispatch(completeTodoItemRequest(todoItem.id));
    }
  };

  const handleIncomplete = (todoItem: TodoItem) => {
    if (todoItem.id) {
      dispatch(incompleteTodoItemRequest(todoItem.id));
    }
  };

  const handleEdit = (todoItem: TodoItem) => {
    setEditingItem(todoItem);
    setFormVisible(true);
  };

  const handleDelete = (todoItem: TodoItem) => {
    confirmDialog({
      message: `Deseja realmente excluir a tarefa "${todoItem.title}"?`,
      header: 'Confirmar Exclusao',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Sim',
      rejectLabel: 'Nao',
      acceptClassName: 'p-button-danger',
      accept: () => {
        if (todoItem.id) {
          dispatch(deleteTodoItemRequest(todoItem.id));
        }
      },
    });
  };

  const handleFormSubmit = (data: CreateTodoItemFormData | UpdateTodoItemFormData) => {
    if (editingItem) {
      const input: UpdateTodoItemInput = {
        id: editingItem.id!,
        title: data.title,
        description: data.description || undefined,
        dueDate: data.dueDate || undefined,
        priority: data.priority,
      };
      dispatch(updateTodoItemRequest(input));
    } else if (listId) {
      const input: CreateTodoItemInput = {
        todoListId: listId,
        title: data.title,
        description: data.description || undefined,
        dueDate: data.dueDate || undefined,
        priority: data.priority,
      };
      dispatch(createTodoItemRequest(input));
    }
  };

  const handleFormHide = () => {
    setFormVisible(false);
    setEditingItem(null);
  };

  const handlePageChange = (event: PaginatorPageChangeEvent) => {
    const newPage = event.page + 1;
    if (listId) {
      dispatch(loadTodoItemsRequest({ todoListId: listId, page: newPage }));
    }
  };

  const handleFilterCompletedChange = (value: boolean | null) => {
    dispatch(setItemsFilterCompleted(value));
    if (listId) {
      dispatch(loadTodoItemsRequest({ todoListId: listId, page: 1, isCompleted: value }));
    }
  };

  const handleFilterPriorityChange = (value: TodoPriority | null) => {
    dispatch(setItemsFilterPriority(value));
    if (listId) {
      dispatch(loadTodoItemsRequest({ todoListId: listId, page: 1, priority: value }));
    }
  };

  const handleNewItem = () => {
    setEditingItem(null);
    setFormVisible(true);
  };

  const isLoadingList = listLoadingState === 'pending';
  const isLoadingItems = itemsLoadingState === 'pending';

  const loadingContent = (
    <div className="flex flex-column gap-2">
      {[1, 2, 3, 4, 5].map((i) => (
        <Skeleton key={i} height="80px" />
      ))}
    </div>
  );

  // List not found
  if (!isLoadingList && !selectedList && listLoadingState === 'completed') {
    return (
      <PageLayout
        title="Lista nao encontrada"
        breadcrumb={[
          { label: 'Tarefas', path: '/todos' },
          { label: 'Nao encontrada' },
        ]}
        actions={[
          {
            label: 'Voltar',
            icon: 'pi pi-arrow-left',
            severity: 'secondary',
            onClick: () => navigate('/todos'),
          },
        ]}
      >
        <Message severity="error" text="Lista de tarefas nao encontrada" className="w-full" />
      </PageLayout>
    );
  }

  const emptyContent = (
    <div className="flex flex-column align-items-center justify-content-center py-8">
      <i className="pi pi-check-square text-6xl text-300 mb-4" />
      <h3 className="text-500 m-0">Nenhuma tarefa</h3>
      <p className="text-400 mt-2">
        {canCreateItems
          ? 'Clique no botao acima para criar sua primeira tarefa.'
          : 'Esta lista ainda nao possui tarefas.'}
      </p>
    </div>
  );

  return (
    <PageLayout
      title={selectedList?.title || 'Carregando...'}
      subtitle={selectedList?.description || undefined}
      breadcrumb={[
        { label: 'Tarefas', path: '/todos' },
        { label: selectedList?.title || 'Carregando...' },
      ]}
      actions={[
        {
          label: 'Nova Tarefa',
          icon: 'pi pi-plus',
          onClick: handleNewItem,
          visible: canCreateItems,
        },
      ]}
      loading={isLoadingList}
      loadingContent={<Skeleton height="400px" />}
    >
      <Toast ref={toast} />
      <ConfirmDialog />

      {/* Filters */}
      <div className="flex gap-3 mb-4">
        <div className="flex flex-column gap-1">
          <label className="text-sm text-500">Status</label>
          <Dropdown
            value={filterCompleted}
            options={statusFilterOptions}
            onChange={(e) => handleFilterCompletedChange(e.value)}
            placeholder="Todas"
            className="w-10rem"
          />
        </div>
        <div className="flex flex-column gap-1">
          <label className="text-sm text-500">Prioridade</label>
          <Dropdown
            value={filterPriority}
            options={priorityFilterOptions}
            onChange={(e) => handleFilterPriorityChange(e.value)}
            placeholder="Todas"
            className="w-10rem"
          />
        </div>
      </div>

      {/* Items list */}
      {isLoadingItems ? (
        loadingContent
      ) : todoItems.length === 0 ? (
        emptyContent
      ) : (
        <>
          <div className="flex flex-column">
            {todoItems.map((todoItem) => (
              <TodoItemCard
                key={todoItem.id}
                todoItem={todoItem}
                onComplete={canCompleteItems ? handleComplete : undefined}
                onIncomplete={canCompleteItems ? handleIncomplete : undefined}
                onEdit={canEditItems ? handleEdit : undefined}
                onDelete={canDeleteItems ? handleDelete : undefined}
                canComplete={canCompleteItems}
                canEdit={canEditItems}
                canDelete={canDeleteItems}
                completeLoading={completeState === 'pending'}
                deleteLoading={deleteState === 'pending'}
              />
            ))}
          </div>

          {totalCount > PAGE_SIZE && (
            <div className="flex justify-content-center mt-4">
              <Paginator
                first={(currentPage - 1) * PAGE_SIZE}
                rows={PAGE_SIZE}
                totalRecords={totalCount}
                onPageChange={handlePageChange}
                template="FirstPageLink PrevPageLink PageLinks NextPageLink LastPageLink"
              />
            </div>
          )}
        </>
      )}

      <TodoItemForm
        visible={formVisible}
        onHide={handleFormHide}
        onSubmit={handleFormSubmit}
        todoItem={editingItem}
        loading={saveState === 'pending'}
      />
    </PageLayout>
  );
}

export default TodoItemsPage;
