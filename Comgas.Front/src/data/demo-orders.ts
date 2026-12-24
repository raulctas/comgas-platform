import type { Schemas } from 'libs/api/schemas';

import { CONTRACTS } from './contracts';
import { PICKUP_POINTS } from './pickup-points';
import { PRODUCTS } from './products';

const contract = CONTRACTS.find(({ contractNumber }) => contractNumber === 'CG-2027-000102-5')!;
const refill = PRODUCTS.find(({ slug }) => slug === 'recarga-10kg')!;
const point = PICKUP_POINTS.find(({ name }) => name === 'COMGAS Abreus')!;
const total = { amount: refill.price.amount * 2, currencyId: refill.price.currencyId };

/** Un pedido entregado del cliente de ejemplo, para ver su cuenta y repetirlo en el modo simulado. */
export const DEMO_ORDER: Schemas['OrderDetailDto'] = {
  reservationCode: 'DEMPEDXX23',
  status: 'Delivered',
  createdAt: '2026-12-05T15:00:00Z',
  paidAt: '2026-12-05T15:05:00Z',
  pickupAvailableFrom: '2026-12-07T13:00:00Z',
  isNotCollected: false,
  deliveredAt: '2026-12-08T14:30:00Z',
  cancelledAt: null,
  contract: {
    contractNumber: contract.contractNumber,
    holderMaskedName: 'Y. Rodríguez L.',
    municipalityName: 'Abreus',
    provinceName: 'Cienfuegos',
  },
  pickupPoint: point,
  hasPickupCode: false,
  payer: { fullName: 'Lucía Rodríguez', emailMasked: 'c***@example.com' },
  pickupPerson: { fullName: 'Y. Rodríguez L.', nationalIdMasked: '*******2345', isHolder: true },
  lines: [
    {
      productId: refill.productId,
      slug: refill.slug,
      type: refill.type,
      unitPrice: refill.price,
      itemsQuantity: 2,
      lineTotal: total,
    },
  ],
  subtotal: total,
  total,
  expectedReturnedCylindersQuantity: 2,
  timeline: [
    { occurredAt: '2026-12-05T15:00:00Z', type: 'StatusChanged', status: 'Placed', note: null },
    { occurredAt: '2026-12-08T14:30:00Z', type: 'StatusChanged', status: 'Delivered', note: null },
  ],
  canRetryPayment: false,
};

/** La fila de «Mis pedidos» de un pedido. */
export const toOrderSummary = (order: Schemas['OrderDetailDto']): Schemas['OrderSummaryDto'] => ({
  reservationCode: order.reservationCode,
  createdAt: order.createdAt,
  status: order.status,
  contractNumber: order.contract.contractNumber,
  municipalityName: order.contract.municipalityName,
  total: order.total,
  itemsQuantity: order.lines.reduce((sum, { itemsQuantity }) => sum + itemsQuantity, 0),
});
