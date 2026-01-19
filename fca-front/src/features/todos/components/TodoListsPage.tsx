import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { Skeleton } from 'primereact/skeleton';
import { Toast } from 'primereact/toast';
import { ConfirmDialog, confirmDialog } from 'primereact/confirmdialog';
import { Paginator, type PaginatorPageChangeEvent } from 'primereact/paginator';
import { useAppDispatch, useAppSelector } from '../../../store';
import {
  loadTodoListsRequest,
  createTodoListRequest,
  updateTodoListRequest,
  deleteTodoListRequest,
  resetTodoListsSaveState,
  resetTodoListsDeleteState,
  selectTodoLists,
  selectTodoListsLoadingState,
  selectTodoListsSaveState,
  selectTodoListsDeleteState,
  selectTodoListsPage,
  selectTodoListsTotalCount,
  selectTodosError,
} from '../todosSlice';
import { useTodoPermissions } from '../hooks/useTodoPermissions';
import { PageLayout } from '../../../components/layout/PageLayout';
import { TodoListCard } from './TodoListCard';
import { TodoListForm } from './TodoListForm';
import type { TodoList, CreateTodoListInput, UpdateTodoListInput } from '../todos.types';
import type { CreateTodoListFormData, UpdateTodoListFormData } from '../todos.schemas';

const PAGE_SIZE = 10;

export function TodoListsPage() {
  const dispatch = useAppDispatch();
  const navigate = useNavigate();
  const toast = useRef<Toast>(null);

  const todoLists = useAppSelector(selectTodoLists);
  const loadingState = useAppSelector(selectTodoListsLoadingState);
  const saveState = useAppSelector(selectTodoListsSaveState);
  const deleteState = useAppSelector(selectTodoListsDeleteState);
  const currentPage = useAppSelector(selectTodoListsPage);
  const totalCount = useAppSelector(selectTodoListsTotalCount);
  const error = useAppSelector(selectTodosError);

  const { canCreateLists, canEditLists, canDeleteLists } = useTodoPermissions();

  const [formVisible, setFormVisible] = useState(false);
  const [editingList, setEditingList] = useState<TodoList | null>(null);

  useEffect(() => {
    dispatch(loadTodoListsRequest({ page: 1 }));
  }, [dispatch]);

  // Handle save state changes
  useEffect(() => {
    if (saveState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: editingList ? 'Lista atualizada com sucesso' : 'Lista criada com sucesso',
        life: 3000,
      });
      setFormVisible(false);
      setEditingList(null);
      dispatch(resetTodoListsSaveState());
    } else if (saveState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetTodoListsSaveState());
    }
  }, [saveState, error, editingList, dispatch]);

  // Handle delete state changes
  useEffect(() => {
    if (deleteState === 'completed') {
      toast.current?.show({
        severity: 'success',
        summary: 'Sucesso',
        detail: 'Lista excluida com sucesso',
        life: 3000,
      });
      dispatch(resetTodoListsDeleteState());
    } else if (deleteState === 'error' && error) {
      toast.current?.show({
        severity: 'error',
        summary: 'Erro',
        detail: error,
        life: 5000,
      });
      dispatch(resetTodoListsDeleteState());
    }
  }, [deleteState, error, dispatch]);

  const handleView = (todoList: TodoList) => {
    navigate(`/todos/${todoList.id}`);
  };

  const handleEdit = (todoList: TodoList) => {
    setEditingList(todoList);
    setFormVisible(true);
  };

  const handleDelete = (todoList: TodoList) => {
    confirmDialog({
      message: `Deseja realmente excluir a lista "${todoList.title}"? Todos os itens da lista serao excluidos.`,
      header: 'Confirmar Exclusao',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: 'Sim',
      rejectLabel: 'Nao',
      acceptClassName: 'p-button-danger',
      accept: () => {
        if (todoList.id) {
          dispatch(deleteTodoListRequest(todoList.id));
        }
      },
    });
  };

  const handleFormSubmit = (data: CreateTodoListFormData | UpdateTodoListFormData) => {
    if (editingList) {
      const input: UpdateTodoListInput = {
        id: editingList.id!,
        title: data.title,
        description: data.description || undefined,
      };
      dispatch(updateTodoListRequest(input));
    } else {
      const input: CreateTodoListInput = {
        title: data.title,
        description: data.description || undefined,
      };
      dispatch(createTodoListRequest(input));
    }
  };

  const handleFormHide = () => {
    setFormVisible(false);
    setEditingList(null);
  };

  const handlePageChange = (event: PaginatorPageChangeEvent) => {
    const newPage = event.page + 1;
    dispatch(loadTodoListsRequest({ page: newPage }));
  };

  const handleNewList = () => {
    setEditingList(null);
    setFormVisible(true);
  };

  const isLoading = loadingState === 'pending';

  const loadingContent = (
    <div className="grid">
      {[1, 2, 3, 4, 5, 6].map((i) => (
        <div key={i} className="col-12 md:col-6 lg:col-4">
          <Skeleton height="180px" />
        </div>
      ))}
    </div>
  );

  const emptyContent = (
    <div className="flex flex-column align-items-center justify-content-center py-8">
      <i className="pi pi-inbox text-6xl text-300 mb-4" />
      <h3 className="text-500 m-0">Nenhuma lista de tarefas</h3>
      <p className="text-400 mt-2">
        {canCreateLists
          ? 'Clique no botao acima para criar sua primeira lista.'
          : 'Voce nao tem permissao para criar listas.'}
      </p>
    </div>
  );

  return (
    <PageLayout
      title="Tarefas"
      subtitle="Gerencie suas listas de tarefas"
      breadcrumb={[{ label: 'Tarefas' }]}
      actions={[
        {
          label: 'Nova Lista',
          icon: 'pi pi-plus',
          onClick: handleNewList,
          visible: canCreateLists,
        },
      ]}
      loading={isLoading}
      loadingContent={loadingContent}
    >
      <Toast ref={toast} />
      <ConfirmDialog />

      {todoLists.length === 0 ? (
        emptyContent
      ) : (
        <>
          <div className="grid">
            {todoLists.map((todoList) => (
              <div key={todoList.id} className="col-12 md:col-6 lg:col-4">
                <TodoListCard
                  todoList={todoList}
                  onView={handleView}
                  onEdit={canEditLists ? handleEdit : undefined}
                  onDelete={canDeleteLists ? handleDelete : undefined}
                  canEdit={canEditLists}
                  canDelete={canDeleteLists}
                  deleteLoading={deleteState === 'pending'}
                />
              </div>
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

      <TodoListForm
        visible={formVisible}
        onHide={handleFormHide}
        onSubmit={handleFormSubmit}
        todoList={editingList}
        loading={saveState === 'pending'}
      />
    </PageLayout>
  );
}

export default TodoListsPage;
