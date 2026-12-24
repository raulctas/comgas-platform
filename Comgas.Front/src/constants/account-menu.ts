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
  key: 'orders' | 'customers' | 'catalog' | 'contract' | 'account' | 'help';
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

const STAFF_ORDERS: AccountMenuGroup = {
  key: 'orders',
  items: [
    { labelKey: 'dashboard', to: routes.accountDashboard },
    { labelKey: 'deliver', to: routes.accountDeliver },
    { labelKey: 'openOrders', to: routes.accountOrders },
    { labelKey: 'orderHistory', to: routes.accountOrdersHistory },
  ],
};

/** Sin enlaces a la web pública. */
const MANAGER: AccountMenuGroup[] = [
  STAFF_ORDERS,
  { key: 'customers', items: [{ labelKey: 'myCustomers', to: routes.accountCustomers }] },
  ACCOUNT,
];

/** Lo mismo que el gestor, con todos los clientes, los gestores, los precios, los puntos de entrega y los municipios. */
const ADMINISTRATOR: AccountMenuGroup[] = [
  STAFF_ORDERS,
  {
    key: 'customers',
    items: [
      { labelKey: 'allCustomers', to: routes.accountCustomers },
      { labelKey: 'managers', to: routes.accountManagers },
    ],
  },
  {
    key: 'catalog',
    items: [
      { labelKey: 'products', to: routes.accountProducts },
      { labelKey: 'pickupPoints', to: routes.accountPickupPoints },
      { labelKey: 'municipalities', to: routes.accountMunicipalities },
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
  Manager: MANAGER,
  Administrator: ADMINISTRATOR,
};

export const accountMenuGroups = (role: UserRole): AccountMenuGroup[] => MENU_BY_ROLE[role];
