import { type ReactNode } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { BreadCrumb } from 'primereact/breadcrumb';
import { Button } from 'primereact/button';
import type { MenuItem } from 'primereact/menuitem';

export interface PageAction {
  label: string;
  icon?: string;
  onClick?: () => void;
  severity?: 'secondary' | 'success' | 'info' | 'warning' | 'danger' | 'help';
  disabled?: boolean;
  loading?: boolean;
  visible?: boolean;
}

export interface BreadcrumbItem {
  label: string;
  path?: string;
}

export interface PageLayoutProps {
  title: string;
  subtitle?: string;
  breadcrumb?: BreadcrumbItem[];
  actions?: PageAction[];
  loading?: boolean;
  loadingContent?: ReactNode;
  children: ReactNode;
}

export function PageLayout({
  title,
  subtitle,
  breadcrumb = [],
  actions = [],
  loading = false,
  loadingContent,
  children,
}: PageLayoutProps) {
  const navigate = useNavigate();
  const location = useLocation();

  // Convert breadcrumb items to PrimeReact MenuItem format
  const breadcrumbItems: MenuItem[] = breadcrumb.map((item) => ({
    label: item.label,
    command: item.path ? () => navigate(item.path!) : undefined,
    className: item.path ? 'cursor-pointer' : '',
  }));

  // Home item for breadcrumb
  const home: MenuItem = {
    icon: 'pi pi-home',
    command: () => navigate('/'),
  };

  // Filter visible actions
  const visibleActions = actions.filter((action) => action.visible !== false);

  if (loading && loadingContent) {
    return (
      <div className="page-layout">
        {breadcrumb.length > 0 && (
          <BreadCrumb model={breadcrumbItems} home={home} className="mb-3 border-none bg-transparent px-0" />
        )}
        {loadingContent}
      </div>
    );
  }

  return (
    <div className="page-layout">
      {breadcrumb.length > 0 && (
        <BreadCrumb model={breadcrumbItems} home={home} className="mb-3 border-none bg-transparent px-0" />
      )}

      <div className="page-header flex justify-content-between align-items-start mb-4">
        <div className="page-header-titles">
          <h1 className="text-2xl font-semibold m-0 text-900">{title}</h1>
          {subtitle && <p className="text-500 mt-1 mb-0">{subtitle}</p>}
        </div>

        {visibleActions.length > 0 && (
          <div className="page-header-actions flex gap-2">
            {visibleActions.map((action, index) => (
              <Button
                key={index}
                label={action.label}
                icon={action.loading ? 'pi pi-spinner pi-spin' : action.icon}
                onClick={action.onClick}
                severity={action.severity}
                disabled={action.disabled || action.loading}
              />
            ))}
          </div>
        )}
      </div>

      <div className="page-content">{children}</div>
    </div>
  );
}

export default PageLayout;
