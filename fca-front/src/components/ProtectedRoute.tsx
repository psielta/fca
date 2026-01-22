import { type ReactNode } from 'react';
import { Navigate, useLocation } from 'react-router-dom';
import { ProgressSpinner } from 'primereact/progressspinner';
import { useAuth } from '../hooks/useAuth';

interface ProtectedRouteProps {
  children: ReactNode;
  requiredRoles?: string[];
  requiredPermissions?: string[];
  requireAll?: boolean;
}

export function ProtectedRoute({
  children,
  requiredRoles,
  requiredPermissions,
  requireAll = false,
}: ProtectedRouteProps) {
  const location = useLocation();
  const { user, isAuthenticated, isLoading, hasAnyRole, hasAllRoles, hasAnyPermission, hasAllPermissions } = useAuth();

  if (isLoading) {
    return (
      <div className="flex align-items-center justify-content-center min-h-screen">
        <ProgressSpinner />
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  // Administrator bypass - admins have access to everything
  const isAdmin = user?.isAdministrator || hasAnyRole(['Administrator']);
  if (isAdmin) {
    return <>{children}</>;
  }

  if (requiredRoles && requiredRoles.length > 0) {
    const hasRoles = requireAll
      ? hasAllRoles(requiredRoles)
      : hasAnyRole(requiredRoles);
    if (!hasRoles) {
      return <Navigate to="/unauthorized" replace />;
    }
  }

  if (requiredPermissions && requiredPermissions.length > 0) {
    const hasPerms = requireAll
      ? hasAllPermissions(requiredPermissions)
      : hasAnyPermission(requiredPermissions);
    if (!hasPerms) {
      return <Navigate to="/unauthorized" replace />;
    }
  }

  return <>{children}</>;
}

export default ProtectedRoute;
