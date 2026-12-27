import type { Schemas } from 'libs/api/schemas';

export interface CustomerContract {
  contractNumber: string;
  isActive: boolean;
  /** null si el cliente no ha dado su domicilio. */
  municipalityName: string | null;
  /** Todos sus pedidos, y cuántos siguen abiertos. */
  orders: number;
  openOrders: number;
}

/** Cómo está el acceso de un cliente; WithoutAccount, el titular de un contrato sin cuenta. */
export type CustomerStatus = Schemas['CustomerStatus'];

export const CUSTOMER_STATUSES: CustomerStatus[] = [
  'Active',
  'Unconfirmed',
  'Invited',
  'Blocked',
  'WithoutAccount',
];

/** Un cliente: una cuenta con sus contratos, o el titular de un contrato sin cuenta. */
export interface Customer {
  customerId: string;
  status: CustomerStatus;
  fullName: string;
  email: string;
  phone: string | null;
  countryId: string | null;
  languageCode: string;
  contracts: CustomerContract[];
}

export interface CustomerPage {
  totalCount: number;
  totalPages: number;
  items: Customer[];
}

/** Invited: todavía sin contraseña. Inactive: sin acceso. */
export type ManagerStatus = 'Active' | 'Invited' | 'Inactive';

export const MANAGER_STATUSES: ManagerStatus[] = ['Active', 'Invited', 'Inactive'];

export type StaffRole = Schemas['StaffMemberDto']['role'];

/** Alguien del equipo. */
export interface Manager {
  userId: string;
  fullName: string;
  email: string;
  role: StaffRole;
  status: ManagerStatus;
  /** El punto de un gestor; null en los demás y en un gestor que todavía no lo tiene. */
  pickupPoint: { id: string; name: string } | null;
  isTwoFactorEnabled: boolean;
  lastLoginAt: string | null;
}

/** Lo que se hace con una cuenta sin formulario. */
export type AccountAction =
  | 'resendInvitation'
  | 'confirmEmail'
  | 'disableTwoFactor'
  | 'block'
  | 'unblock'
  | 'delete';
