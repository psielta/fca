import { Outlet } from 'react-router-dom';
import { Sidebar } from 'primereact/sidebar';
import { useLayout } from '../../contexts/LayoutContext';
import { AppTopbar } from './AppTopbar';
import { AppSidebar } from './AppSidebar';
import './AdminLayout.css';

export function AdminLayout() {
  const { sidebarVisible, sidebarCollapsed, isMobile, setSidebarVisible } = useLayout();

  return (
    <div className="layout-wrapper">
      <AppTopbar />

      {isMobile ? (
        <Sidebar
          visible={sidebarVisible}
          onHide={() => setSidebarVisible(false)}
          className="layout-mobile-sidebar"
          modal
          showCloseIcon
        >
          <AppSidebar />
        </Sidebar>
      ) : (
        <aside className={`layout-sidebar ${sidebarCollapsed ? 'collapsed' : ''}`}>
          <AppSidebar />
        </aside>
      )}

      <main className={`layout-main ${sidebarCollapsed && !isMobile ? 'sidebar-collapsed' : ''}`}>
        <Outlet />
      </main>
    </div>
  );
}

export default AdminLayout;
