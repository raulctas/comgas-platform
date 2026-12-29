/** Pedidos vistos desde el panel (ya transformados desde los DTO de la API). */
import type { LocalizedText, Money, ProductType } from './catalog';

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

/**
 * Filtro del listado: un estado de la pestaña o, entre los abiertos, los sin recoger y los atascados, y en el
 * historial, los cancelados con dinero por devolver.
 */
export type OrdersFilter = OrderStatus | 'NotCollected' | 'Delayed' | 'RefundPending';

export type ContactChannel = 'Phone' | 'WhatsApp' | 'Email';

export const CONTACT_CHANNELS: ContactChannel[] = ['Phone', 'WhatsApp', 'Email'];

export type ContactResult = 'NoAnswer' | 'WillCollect' | 'Reached' | 'WrongNumber';

export const CONTACT_RESULTS: ContactResult[] = [
  'NoAnswer',
  'WillCollect',
  'Reached',
  'WrongNumber',
];

export const ORDER_FILTERS_BY_TAB: Record<OrdersTab, OrdersFilter[]> = {
  open: [...ORDER_STATUSES_BY_TAB.open, 'NotCollected', 'Delayed'],
  history: [...ORDER_STATUSES_BY_TAB.history, 'RefundPending'],
};

export interface OrderStatusCount {
  status: OrderStatus;
  orders: number;
  /** Los que llevan más de 72 horas sin recoger. */
  notCollected: number;
  /** Los que llevan más de 48 horas pagados o en almacén. */
  delayed: number;
  /** Los cancelados con dinero por devolver. */
  refundPending: number;
}

export interface ManagedOrderSummary {
  reservationCode: string;
  status: OrderStatus;
  createdAt: string;
  paidAt: string | null;
  pickupAvailableFrom: string | null;
  contractNumber: string;
  holderFullName: string;
  /** Quién lo recoge en Cuba, y su teléfono: a quien hay que llamar. */
  pickupFullName: string;
  pickupPhone: string;
  pickupPointName: string;
  productsSummary: string;
  total: Money;
  isNotCollected: boolean;
  isDelayed: boolean;
  /** Desde cuándo está en su estado. */
  statusSince: string;
  /** El último intento de hablar con quien recoge. */
  lastContact: { occurredAt: string; result: ContactResult } | null;
  /** De la cuenta de prueba: no se ha cobrado nada. */
  isTest: boolean;
  /** Lo que falta por devolver de un pedido cancelado. */
  pendingRefund: Money | null;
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
  type: ProductType;
  name: LocalizedText;
  quantity: number;
  unitPrice: Money;
  lineTotal: Money;
}

export interface OrderContact {
  occurredAt: string;
  channel: ContactChannel;
  result: ContactResult;
  note: string | null;
  author: string | null;
}

export interface ManagedOrderEvent {
  occurredAt: string;
  /** Nota interna: la escribe el equipo sin cambiar el pedido. */
  isNote: boolean;
  isContact: boolean;
  isNotCollected: boolean;
  isCylinderReplaced: boolean;
  isRefund: boolean;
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
  isDelayed: boolean;
  /** Desde cuándo está en su estado. */
  statusSince: string;
  contractNumber: string;
  /** El cliente. */
  holder: { fullName: string; phone: string | null; email: string };
  payer: { fullName: string; email: string; phone: string | null; countryId: string };
  /** Quién recoge, con su carné completo. */
  pickupPerson: { fullName: string; nationalId: string; phone: string };
  /** El mensajero que va en su lugar, si lo hay. */
  messenger: { fullName: string; nationalId: string; phone: string } | null;
  pickupPoint: { name: string; address: string; municipalityName: string } | null;
  lines: ManagedOrderLine[];
  subtotal: Money;
  total: Money;
  timeline: ManagedOrderEvent[];
  /** Intentos de hablar con quien recoge, del más antiguo al más reciente. */
  contacts: OrderContact[];
  canBeCancelled: boolean;
  /** De la cuenta de prueba: no se ha cobrado nada. */
  isTest: boolean;
  /** Lo ya devuelto y lo que todavía se puede devolver de lo cobrado. */
  refunded: Money;
  refundable: Money;
  /** Los cilindros entregados que el cliente todavía tiene. */
  replaceableCylinders: string[];
  /** A qué estados puede pasarlo ahora el gestor. */
  allowedStatuses: OrderTargetStatus[];
  /** Versión que se está viendo: la API rechaza el cambio si otra persona lo modificó después. */
  rowVersion: number;
}

/** Un pedido cuyo código de recogida se ha comprobado, con lo que hace falta para entregarlo. */
export type PickupVerification = {
  order: ManagedOrder;
  /** Cilindros llenos que se lleva. */
  cylindersToDeliver: number;
  /** Vacíos que tiene que dejar. */
  cylindersToReturn: number;
  /** Números de los cilindros del contrato. */
  heldCylinders: string[];
};
