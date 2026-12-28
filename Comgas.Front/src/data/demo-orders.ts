import type { Schemas } from 'libs/api/schemas';

import { DEMO_CONTACTS, DEMO_CONTRACT_NUMBER } from './demo-customer';
import { PICKUP_POINTS } from './pickup-points';
import { PRODUCTS } from './products';

const contact = DEMO_CONTACTS[1];
const refill = PRODUCTS.find(({ slug }) => slug === 'recarga-10kg')!;
const point = PICKUP_POINTS.find(({ name }) => name === 'COMGAS Abreus')!;
const total = refill.price;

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
  contract: { contractNumber: DEMO_CONTRACT_NUMBER },
  pickupPoint: point,
  hasPickupCode: false,
  payer: { fullName: 'Lucía Rodríguez', emailMasked: 'c***@example.com' },
  pickupPerson: {
    contactId: contact.contactId,
    fullName: contact.fullName,
    nationalIdMasked: '*******3456',
    phone: contact.phone,
  },
  messenger: null,
  lines: [
    {
      productId: refill.productId,
      slug: refill.slug,
      name: refill.name,
      type: refill.type,
      unitPrice: refill.price,
      itemsQuantity: 1,
      lineTotal: total,
    },
  ],
  subtotal: total,
  total,
  expectedReturnedCylindersQuantity: 1,
  timeline: [
    { occurredAt: '2026-12-05T15:00:00Z', type: 'StatusChanged', status: 'Placed', note: null },
    { occurredAt: '2026-12-08T14:30:00Z', type: 'StatusChanged', status: 'Delivered', note: null },
  ],
  canRetryPayment: false,
  refunded: { amount: 0, currencyId: 'USD' },
  refundable: { amount: 0, currencyId: 'USD' },
  paymentDueAt: null,
};

/** La fila de «Mis pedidos» de un pedido. */
export const toOrderSummary = (order: Schemas['OrderDetailDto']): Schemas['OrderSummaryDto'] => ({
  reservationCode: order.reservationCode,
  createdAt: order.createdAt,
  status: order.status,
  pickupPointName: order.pickupPoint.name,
  pickupFullName: order.pickupPerson.fullName,
  total: order.total,
  itemsQuantity: order.lines.reduce((sum, { itemsQuantity }) => sum + itemsQuantity, 0),
  lines: order.lines.map(({ name, itemsQuantity }) => ({ name, itemsQuantity })),
});

/** El QR de los pedidos del modo simulado: un dibujo de muestra, no un código que se pueda leer. */
export const DEMO_PICKUP_CODE = {
  qrSvg:
    '<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 9 9" shape-rendering="crispEdges"><path fill="#fff" d="M0 0h9v9H0z"/><path d="M1 1h3v3H1zM5 1h3v3H5zM1 5h3v3H1zM5 5h1v1H5zM7 5h1v1H7zM6 6h1v1H6zM5 7h1v1H5zM7 7h1v1H7z"/></svg>',
  verificationCode: 'ABC234',
};
