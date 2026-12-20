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

/**
 * Menú «Mi cuenta» según el rol. Las opciones sin destino aún no están hechas: los pedidos del
 * cliente se enlazan aquí cuando lleguen.
 */
const MENU_BY_ROLE: Record<UserRole, AccountMenuGroup[]> = {
  Customer: [
    { key: 'orders', items: [{ labelKey: 'myOrders' }] },
    { key: 'contract', items: [{ labelKey: 'myContract', to: routes.accountContracts }] },
    ACCOUNT,
    HELP,
  ],
  Manager: [
    {
      key: 'orders',
      items: [
        { labelKey: 'openOrders', to: routes.accountOrders },
        { labelKey: 'orderHistory', to: routes.accountOrdersHistory },
      ],
    },
    ACCOUNT,
    HELP,
  ],
  Administrator: [ACCOUNT, HELP],
};

export const accountMenuGroups = (role: UserRole): AccountMenuGroup[] => MENU_BY_ROLE[role];
