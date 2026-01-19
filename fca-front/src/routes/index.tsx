import { createBrowserRouter, RouterProvider } from 'react-router-dom';
import { Login, Register } from '../features/auth';
import { UserList, UserForm, UserDetail } from '../features/users';
import { ProtectedRoute } from '../components/ProtectedRoute';
import { AdminLayout } from '../components/layout';
import { LayoutProvider } from '../contexts/LayoutContext';
import { Dashboard } from '../pages/Dashboard';
import { USER_PERMISSIONS } from '../features/users';

const router = createBrowserRouter([
  {
    path: '/',
    element: (
      <ProtectedRoute>
        <LayoutProvider>
          <AdminLayout />
        </LayoutProvider>
      </ProtectedRoute>
    ),
    children: [
      { index: true, element: <Dashboard /> },
      {
        path: 'users',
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
            path: 'new',
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.CREATE]}>
                <UserForm />
              </ProtectedRoute>
            ),
          },
          {
            path: ':id',
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.VIEW]}>
                <UserDetail />
              </ProtectedRoute>
            ),
          },
          {
            path: ':id/edit',
            element: (
              <ProtectedRoute requiredPermissions={[USER_PERMISSIONS.EDIT]}>
                <UserForm />
              </ProtectedRoute>
            ),
          },
        ],
      },
      {
        path: 'customers',
        element: (
          <div className="p-4">
            <h1 className="text-2xl font-bold mb-4">Clientes</h1>
            <p>Pagina de gerenciamento de clientes.</p>
          </div>
        ),
      },
      {
        path: 'reports',
        element: (
          <div className="p-4">
            <h1 className="text-2xl font-bold mb-4">Relatorios</h1>
            <p>Pagina de relatorios.</p>
          </div>
        ),
      },
      {
        path: 'settings',
        element: (
          <ProtectedRoute requiredRoles={['admin']}>
            <div className="p-4">
              <h1 className="text-2xl font-bold mb-4">Configuracoes</h1>
              <p>Pagina de configuracoes do sistema.</p>
            </div>
          </ProtectedRoute>
        ),
      },
      {
        path: 'profile',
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
    path: '/login',
    element: <Login />,
  },
  {
    path: '/register',
    element: <Register />,
  },
  {
    path: '/unauthorized',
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
