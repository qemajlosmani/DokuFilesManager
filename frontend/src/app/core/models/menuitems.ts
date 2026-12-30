export type MenuItem = {
  key?: string;
  label?: string;
  icon?: string;
  link?: string;
  collapsed?: boolean;
  subMenu?: MenuItem[];
  isTitle?: boolean;
  badge?: {
    text: string;
    variant: string;
  };
  parentKey?: string;
  disabled?: boolean;
  isVisible?: boolean;
  restrictedToRole?: string;
  state?: any;
  isDynamic?: boolean;
  queryParams?: Record<string, string>;
  isAction?: boolean;
  /** Right needed to see the entry, for example "users.Read". */
  policy?: string;
};

export const MENU: MenuItem[] = [
  {
    key: 'home',
    icon: 'house',
    label: 'Home',
    link: '/',
  },
  {
    key: 'myfiles',
    icon: 'folder',
    label: 'My Files',
    link: '/files',
  },
  {
    key: 'starred',
    icon: 'star',
    label: 'Starred',
    link: '/files',
    queryParams: { preset: 'Starred' },
  },
  {
    key: 'documents',
    label: 'Documents',
    isTitle: true,
  },
  {
    key: 'app-categories',
    icon: 'folder',
    label: 'Categories',
    collapsed: true,
    isDynamic: true,
    subMenu: [],
  },
  {
    key: 'app-category-new',
    icon: 'folder-plus',
    label: 'New Category',
    isAction: true,
    policy: 'categories.Create',
  },
  {
    key: 'filetypes',
    label: 'File Types',
    isTitle: true,
  },
  {
    key: 'spreadsheets',
    icon: 'table-2',
    label: 'Spreadsheets',
    link: '/files',
    queryParams: { preset: 'Spreadsheets' },
  },
  {
    key: 'images',
    icon: 'image',
    label: 'Images',
    link: '/files',
    queryParams: { preset: 'Images' },
  },
  {
    key: 'scanned',
    icon: 'scan-text',
    label: 'Scanned',
    link: '/files',
    queryParams: { preset: 'Scanner' },
  },
  {
    key: 'system',
    label: 'System',
    isTitle: true,
  },
  {
    key: 'users',
    icon: 'users',
    label: 'Users',
    link: '/users',
    policy: 'users.Read',
  },
  {
    key: 'groups',
    icon: 'shield',
    label: 'Groups',
    link: '/groups',
    policy: 'permissions.groups.Read',
  },
];
