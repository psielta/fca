import { useRef } from 'react';
import { useNavigate } from 'react-router-dom';
import { Button } from 'primereact/button';
import { Avatar } from 'primereact/avatar';
import { Menu } from 'primereact/menu';
import type { MenuItem } from 'primereact/menuitem';
import { useAuth } from '../../hooks/useAuth';
import { useLayout } from '../../contexts/LayoutContext';
import { ThemeToggle } from './ThemeToggle';

export function AppTopbar() {
  const navigate = useNavigate();
  const userMenuRef = useRef<Menu>(null);
  const { user, logout } = useAuth();
  const { toggleSidebar } = useLayout();

  const userMenuItems: MenuItem[] = [
    {
      label: 'Perfil',
      icon: 'pi pi-user',
      command: () => navigate('/profile'),
    },
    {
      label: 'Configuracoes',
      icon: 'pi pi-cog',
      command: () => navigate('/settings'),
    },
    { separator: true },
    {
      label: 'Sair',
      icon: 'pi pi-sign-out',
      command: () => {
        logout();
        navigate('/login');
      },
    },
  ];

  const getInitials = (name: string | undefined) => {
    if (!name) return 'U';
    const parts = name.split(' ');
    if (parts.length >= 2) {
      return `${parts[0][0]}${parts[parts.length - 1][0]}`.toUpperCase();
    }
    return name.substring(0, 2).toUpperCase();
  };

  return (
    <header className="layout-topbar">
      <div className="layout-topbar-left">
        <Button
          icon="pi pi-bars"
          rounded
          text
          severity="secondary"
          aria-label="Toggle Menu"
          onClick={toggleSidebar}
        />
        <a href="/" className="layout-topbar-logo">
          <img src="/logo.svg" alt="FCA Logo" style={{ height: '32px', width: 'auto' }} />
          <span>FCA</span>
        </a>
      </div>

      <div className="layout-topbar-right">
        <ThemeToggle />

        <div
          className="layout-topbar-user"
          onClick={(e) => userMenuRef.current?.toggle(e)}
          aria-haspopup
          aria-controls="user-menu"
        >
          <div className="layout-topbar-user-info">
            <span className="layout-topbar-user-name">{user?.fullName || 'Usuario'}</span>
            <span className="layout-topbar-user-role">{user?.isAdministrator ? 'Administrador' : 'Usuario'}</span>
          </div>
          <Avatar
            label={getInitials(user?.fullName)}
            shape="circle"
            size="normal"
            style={{ backgroundColor: '#ff2681', color: '#ffffff' }}
          />
        </div>

        <Menu
          ref={userMenuRef}
          model={userMenuItems}
          popup
          id="user-menu"
          popupAlignment="right"
        />
      </div>
    </header>
  );
}

export default AppTopbar;
