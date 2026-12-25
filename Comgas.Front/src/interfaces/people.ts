export interface CustomerContract {
  contractNumber: string;
  isActive: boolean;
  /** null si el cliente no ha dado su domicilio. */
  municipalityName: string | null;
  /** Todos sus pedidos, y cuántos siguen abiertos. */
  orders: number;
  openOrders: number;
}

/** Un cliente: una cuenta con sus contratos, o el titular de un contrato sin cuenta. */
export interface Customer {
  customerId: string;
  hasAccount: boolean;
  isEmailConfirmed: boolean;
  fullName: string;
  email: string;
  phone: string | null;
  contracts: CustomerContract[];
}

export interface CustomerPage {
  totalCount: number;
  totalPages: number;
  items: Customer[];
}

export interface Manager {
  userId: string;
  fullName: string;
  email: string;
  /** Pending: invitado, pero todavía sin contraseña. */
  status: 'Active' | 'Pending' | 'Inactive';
  lastLoginAt: string | null;
}
