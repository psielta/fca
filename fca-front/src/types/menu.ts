export interface MenuItem {
  label: string;
  icon?: string;
  to?: string;
  command?: () => void;
  items?: MenuItem[];
  requiredRoles?: string[];
  requiredPermissions?: string[];
  badge?: string;
  badgeSeverity?: 'success' | 'info' | 'warning' | 'danger';
  visible?: boolean;
  disabled?: boolean;
  separator?: boolean;
}

export interface MenuModel {
  label?: string;
  items: MenuItem[];
}
