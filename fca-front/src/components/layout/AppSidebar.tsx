import { useMemo } from 'react';
import { useNavigate, useLocation } from 'react-router-dom';
import { useAuth } from '../../hooks/useAuth';
import { useLayout } from '../../contexts/LayoutContext';
import type { MenuItem } from '../../types/menu';

const menuConfig: MenuItem[] = [
  { label: 'Dashboard', icon: 'pi pi-home', to: '/' },
  {
    label: 'Cadastros',
    icon: 'pi pi-folder',
    items: [
      { label: 'Usuarios', icon: 'pi pi-users', to: '/users', requiredPermissions: ['Users.View'] },
      { label: 'Clientes', icon: 'pi pi-id-card', to: '/customers' },
    ],
  },
  { label: 'Relatorios', icon: 'pi pi-chart-bar', to: '/reports' },
  { label: 'Configuracoes', icon: 'pi pi-cog', to: '/settings', requiredRoles: ['admin'] },
];

interface MenuItemComponentProps {
  item: MenuItem;
  isActive: boolean;
  collapsed: boolean;
  onNavigate: (to: string) => void;
}

function MenuItemComponent({ item, isActive, collapsed, onNavigate }: MenuItemComponentProps) {
  if (!item.to) return null;

  return (
    <button
      className={`menu-item-link ${isActive ? 'active' : ''}`}
      onClick={() => onNavigate(item.to!)}
      title={collapsed ? item.label : undefined}
    >
      {item.icon && <i className={item.icon} />}
      <span>{item.label}</span>
    </button>
  );
}

interface MenuSectionProps {
  item: MenuItem;
  pathname: string;
  collapsed: boolean;
  onNavigate: (to: string) => void;
  filterByRole: (items: MenuItem[]) => MenuItem[];
}

function MenuSection({ item, pathname, collapsed, onNavigate, filterByRole }: MenuSectionProps) {
  const filteredItems = item.items ? filterByRole(item.items) : [];

  if (item.items && filteredItems.length === 0) {
    return null;
  }

  if (item.to) {
    return (
      <MenuItemComponent
        item={item}
        isActive={pathname === item.to}
        collapsed={collapsed}
        onNavigate={onNavigate}
      />
    );
  }

  if (item.items && !collapsed) {
    return (
      <div className="menu-section">
        <div className="menu-section-label">{item.label}</div>
        {filteredItems.map((subItem) => (
          <MenuItemComponent
            key={subItem.to || subItem.label}
            item={subItem}
            isActive={pathname === subItem.to}
            collapsed={collapsed}
            onNavigate={onNavigate}
          />
        ))}
      </div>
    );
  }

  if (item.items && collapsed) {
    return (
      <>
        {filteredItems.map((subItem) => (
          <MenuItemComponent
            key={subItem.to || subItem.label}
            item={subItem}
            isActive={pathname === subItem.to}
            collapsed={collapsed}
            onNavigate={onNavigate}
          />
        ))}
      </>
    );
  }

  return null;
}

export function AppSidebar() {
  const navigate = useNavigate();
  const location = useLocation();
  const { user, hasAnyRole, hasAnyPermission } = useAuth();
  const { sidebarCollapsed, isMobile, setSidebarVisible } = useLayout();

  // Check if user is Administrator (bypass all permission checks)
  const isAdmin = useMemo(
    () => user?.isAdministrator || hasAnyRole(['Administrator']),
    [user?.isAdministrator, hasAnyRole]
  );

  const filterByRole = useMemo(() => {
    return (items: MenuItem[]): MenuItem[] => {
      return items.filter((item) => {
        // Administrators have access to everything
        if (isAdmin) {
          return true;
        }

        // Check required roles
        if (item.requiredRoles && item.requiredRoles.length > 0) {
          if (!hasAnyRole(item.requiredRoles)) {
            return false;
          }
        }

        // Check required permissions
        if (item.requiredPermissions && item.requiredPermissions.length > 0) {
          if (!hasAnyPermission(item.requiredPermissions)) {
            return false;
          }
        }

        return true;
      });
    };
  }, [isAdmin, hasAnyRole, hasAnyPermission]);

  const filteredMenu = useMemo(() => {
    return filterByRole(menuConfig);
  }, [filterByRole]);

  const handleNavigate = (to: string) => {
    navigate(to);
    if (isMobile) {
      setSidebarVisible(false);
    }
  };

  return (
    <div className="layout-sidebar-content">
      <nav>
        {filteredMenu.map((item) => (
          <MenuSection
            key={item.to || item.label}
            item={item}
            pathname={location.pathname}
            collapsed={sidebarCollapsed && !isMobile}
            onNavigate={handleNavigate}
            filterByRole={filterByRole}
          />
        ))}
      </nav>
    </div>
  );
}

export default AppSidebar;
