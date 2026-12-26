import type { ManagedOrder } from 'interfaces/managed-orders';
import type { Schemas } from 'libs/api/schemas';
import { contactSchema } from 'libs/validation';

/** Quién ha venido: alguien del pedido, por su carné, u otra persona, con sus datos escritos. */
export type Collector =
  | { type: 'known'; person: ManagedOrder['pickupPerson'] }
  | { type: 'other'; fullName: string; nationalId: string; isCustomerIdSeen: boolean };

export const otherSchema = contactSchema.pick({ fullName: true, nationalId: true });

/** Quien se lleva el pedido, como lo espera la API, o null si falta algo. */
export const toCollector = (collector: Collector): Schemas['OrderCollectorInput'] | null => {
  if (collector.type === 'known') {
    const { fullName, nationalId } = collector.person;
    return { fullName, nationalId };
  }
  const parsed = otherSchema.safeParse(collector);
  return parsed.success && collector.isCustomerIdSeen ? parsed.data : null;
};
