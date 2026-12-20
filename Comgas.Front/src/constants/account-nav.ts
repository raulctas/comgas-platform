import type { UserRole } from 'queries/accounts';

import { routes } from './routes';

export type AccountNavItem = {
  to: string;
  /** Clave de accountArea.nav. */
  labelKey: string;
};

const PROFILE: AccountNavItem = { to: routes.account, labelKey: 'profile' };

/**
 * Menús de la cuenta según el rol. Por ahora todos ven sus datos; los pedidos del gestor
 * y el contrato y los pedidos del cliente se añaden aquí cuando estén hechos.
 */
const NAV_BY_ROLE: Record<UserRole, AccountNavItem[]> = {
  Customer: [PROFILE],
  Manager: [PROFILE],
  Administrator: [PROFILE],
};

export const accountNavItems = (role: UserRole): AccountNavItem[] => NAV_BY_ROLE[role];
