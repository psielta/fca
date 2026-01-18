import { createBrowserRouter, RouterProvider } from 'react-router-dom';
import App from '../App';

// Defina suas rotas aqui
const router = createBrowserRouter([
  {
    path: '/',
    element: <App />,
    // children: [
    //   { path: 'about', element: <About /> },
    //   { path: 'contact', element: <Contact /> },
    // ],
  },
]);

export function AppRouter() {
  return <RouterProvider router={router} />;
}

export default router;
