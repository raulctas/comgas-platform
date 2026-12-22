/** Pedidos vistos desde el panel (ya transformados desde los DTO de la API). */
import type { Money } from './catalog';

export type OrderStatus =
  | 'Placed'
  | 'Paid'
  | 'InWarehouse'
  | 'ReadyForPickup'
  | 'Delivered'
  | 'Incident'
  | 'Cancelled'
  | 'Refunded';

/** Estados a los que puede pasar un pedido el gestor. */
export type OrderTargetStatus = Extract<OrderStatus, 'InWarehouse' | 'ReadyForPickup' | 'Incident'>;

/** Pestañas del listado: abiertos (en curso) e historial (terminados). */
export type OrdersTab = 'open' | 'history';

export const ORDER_STATUSES_BY_TAB: Record<OrdersTab, OrderStatus[]> = {
  open: ['Placed', 'Paid', 'InWarehouse', 'ReadyForPickup', 'Incident'],
  history: ['Delivered', 'Cancelled', 'Refunded'],
};

/** Filtro del listado: un estado de la pestaña o, entre los abiertos, los que nadie ha recogido. */
export type OrdersFilter = OrderStatus | 'NotCollected';

export const ORDER_FILTERS_BY_TAB: Record<OrdersTab, OrdersFilter[]> = {
  open: [...ORDER_STATUSES_BY_TAB.open, 'NotCollected'],
  history: ORDER_STATUSES_BY_TAB.history,
};

export interface OrderStatusCount {
  status: OrderStatus;
  orders: number;
  /** Los que llevan más de 72 horas sin recoger. */
  notCollected: number;
}

export interface ManagedOrderSummary {
  reservationCode: string;
  status: OrderStatus;
  createdAt: string;
  paidAt: string | null;
  pickupAvailableFrom: string | null;
  contractNumber: string;
  holderFullName: string;
  holderPhone: string;
  pickupPointName: string;
  productsSummary: string;
  total: Money;
  isNotCollected: boolean;
  allowedStatuses: OrderTargetStatus[];
  rowVersion: number;
}

export interface ManagedOrderPage {
  pageIndex: number;
  totalCount: number;
  totalPages: number;
  items: ManagedOrderSummary[];
}

export interface ManagedOrderLine {
  slug: string;
  quantity: number;
  unitPrice: Money;
  lineTotal: Money;
}

export interface ManagedOrderEvent {
  occurredAt: string;
  /** Nota interna: la escribe el equipo sin cambiar el pedido. */
  isNote: boolean;
  status: OrderStatus | null;
  note: string | null;
  /** Quién lo hizo. */
  author: string | null;
}

export interface ManagedOrder {
  reservationCode: string;
  status: OrderStatus;
  createdAt: string;
  paidAt: string | null;
  pickupAvailableFrom: string | null;
  deliveredAt: string | null;
  cancelledAt: string | null;
  isNotCollected: boolean;
  contractNumber: string;
  municipalityName: string;
  provinceName: string;
  holder: { fullName: string; nationalId: string; phone: string; email: string; address: string };
  payer: { fullName: string; email: string; phone: string | null; countryId: string };
  /** Quién recoge: el titular o la persona autorizada en el pedido (con su carné completo). */
  pickupPerson: { fullName: string; nationalId: string; isHolder: boolean };
  pickupPoint: { name: string; address: string; municipalityName: string } | null;
  lines: ManagedOrderLine[];
  subtotal: Money;
  total: Money;
  timeline: ManagedOrderEvent[];
  /** A qué estados puede pasarlo ahora el gestor. */
  allowedStatuses: OrderTargetStatus[];
  /** Versión que se está viendo: la API rechaza el cambio si otra persona lo modificó después. */
  rowVersion: number;
}
