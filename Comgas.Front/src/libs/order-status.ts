import type { OrderStatus } from 'interfaces/managed-orders';

/** Pagado y todavía sin llegar al punto: su fecha de recogida es la más tardía prevista. */
export const isPreparing = (status: OrderStatus) => status === 'Paid' || status === 'InWarehouse';
