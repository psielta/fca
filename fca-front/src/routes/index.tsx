import { createBrowserRouter, RouterProvider } from "react-router-dom";
import { ProtectedRoute } from "../components/ProtectedRoute";
import { AdminLayout } from "../components/layout";
import { LayoutProvider } from "../contexts/LayoutContext";
import { Login, Register } from "../features/auth";
import {
  TODO_ITEM_PERMISSIONS,
  TODO_LIST_PERMISSIONS,
  TodoItemsPage,
  TodoListsPage,
} from "../features/todos";
import {
  USER_PERMISSIONS,
  UserDetail,
  UserForm,
  UserList,
} from "../features/users";

const router = createBrowserRouter([
  {
    path: "/",
    element: (
      <ProtectedRoute>
        <LayoutProvider>
          <AdminLayout />
        </LayoutProvider>
      </ProtectedRoute>
    ),
    children: [
      {
        path: "users",
        children: [
          {
            index: true,
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.VIEW]}>
                <UserList />
              </ProtectedRoute>
            ),
          },
          {
            path: "new",
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.CREATE]}>
                <UserForm />
              </ProtectedRoute>
            ),
          },
          {
            path: ":id",
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.VIEW]}>
                <UserDetail />
              </ProtectedRoute>
            ),
          },
          {
            path: ":id/edit",
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.EDIT]}>
                <UserForm />
              </ProtectedRoute>
            ),
          },
        ],
      },
      {
        path: "todos",
        children: [
          {
            index: true,
            element: (
              <ProtectedRoute
                requiredPermissions={[TODO_LIST_PERMISSIONS.VIEW]}
              >
                <TodoListsPage />
              </ProtectedRoute>
            ),
          },
          {
            path: ":listId",
            element: (
              <ProtectedRoute
                requiredPermissions={[TODO_ITEM_PERMISSIONS.VIEW]}
              >
                <TodoItemsPage />
              </ProtectedRoute>
            ),
          },
        ],
      },

      {
        path: "profile",
        element: (
          <div className="p-4">
            <h1 className="text-2xl font-bold mb-4">Meu Perfil</h1>
            <p>Pagina de perfil do usuario.</p>
          </div>
        ),
      },
    ],
  },
  {
    path: "/login",
    element: <Login />,
  },
  {
    path: "/register",
    element: <Register />,
  },
  {
    path: "/unauthorized",
    element: (
      <div className="flex align-items-center justify-content-center min-h-screen">
        <div className="text-center">
          <h1>Acesso Negado</h1>
          <p>Voce nao tem permissao para acessar esta pagina.</p>
        </div>
      </div>
    ),
  },
]);

export function AppRouter() {
  return <RouterProvider router={router} />;
}

export default router;
