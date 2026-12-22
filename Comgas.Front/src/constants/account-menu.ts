import type { UserRole } from 'queries/accounts';

import { routes } from './routes';

export type AccountMenuItem = {
  /** Clave de accountArea.items. */
  labelKey: string;
  /** Sin destino todavía: se muestra como «Próximamente». */
  to?: string;
};

export type AccountMenuGroup = {
  /** Clave de accountArea.groups; también elige el icono. */
  key: 'orders' | 'contract' | 'account' | 'help';
  items: AccountMenuItem[];
};

const ACCOUNT: AccountMenuGroup = {
  key: 'account',
  items: [{ labelKey: 'profile', to: routes.account }],
};

const HELP: AccountMenuGroup = {
  key: 'help',
  items: [
    { labelKey: 'contact', to: routes.contact },
    { labelKey: 'faq', to: routes.faq },
    { labelKey: 'complaints', to: routes.complaints },
  ],
};

/** Gestores y, por ahora, administradores: sus pedidos y sus datos, sin enlaces a la web pública. */
const STAFF: AccountMenuGroup[] = [
  {
    key: 'orders',
    items: [
      { labelKey: 'dashboard', to: routes.accountDashboard },
      { labelKey: 'openOrders', to: routes.accountOrders },
      { labelKey: 'orderHistory', to: routes.accountOrdersHistory },
    ],
  },
  ACCOUNT,
];

/**
 * Menú «Mi cuenta» según el rol. Una opción sin destino se muestra como «Próximamente».
 */
const MENU_BY_ROLE: Record<UserRole, AccountMenuGroup[]> = {
  Customer: [
    { key: 'orders', items: [{ labelKey: 'myOrders', to: routes.myOrders }] },
    { key: 'contract', items: [{ labelKey: 'myContract', to: routes.accountContracts }] },
    ACCOUNT,
    HELP,
  ],
  Manager: STAFF,
  Administrator: STAFF,
};

export const accountMenuGroups = (role: UserRole): AccountMenuGroup[] => MENU_BY_ROLE[role];
