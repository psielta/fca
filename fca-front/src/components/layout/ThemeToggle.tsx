import { useRef } from 'react';
import { Button } from 'primereact/button';
import { Menu } from 'primereact/menu';
import type { MenuItem } from 'primereact/menuitem';
import { useTheme } from '../../hooks';

export function ThemeToggle() {
  const menuRef = useRef<Menu>(null);
  const { mode, setLight, setDark, setAuto } = useTheme();

  const getIcon = () => {
    switch (mode) {
      case 'light':
        return 'pi pi-sun';
      case 'dark':
        return 'pi pi-moon';
      case 'auto':
        return 'pi pi-desktop';
      default:
        return 'pi pi-sun';
    }
  };

  const menuItems: MenuItem[] = [
    {
      label: 'Claro',
      icon: 'pi pi-sun',
      command: setLight,
      className: mode === 'light' ? 'p-menuitem-active' : '',
    },
    {
      label: 'Escuro',
      icon: 'pi pi-moon',
      command: setDark,
      className: mode === 'dark' ? 'p-menuitem-active' : '',
    },
    {
      label: 'Automatico',
      icon: 'pi pi-desktop',
      command: setAuto,
      className: mode === 'auto' ? 'p-menuitem-active' : '',
    },
  ];

  return (
    <>
      <Button
        icon={getIcon()}
        rounded
        text
        severity="secondary"
        aria-label="Alternar tema"
        aria-haspopup
        aria-controls="theme-menu"
        onClick={(e) => menuRef.current?.toggle(e)}
      />
      <Menu
        ref={menuRef}
        model={menuItems}
        popup
        id="theme-menu"
        popupAlignment="right"
      />
    </>
  );
}

export default ThemeToggle;
