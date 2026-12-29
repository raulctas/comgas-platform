import { keepPreviousData, useQuery } from '@tanstack/react-query';

import type { LocalizedText, Money, PickupPoint, ProductType } from 'interfaces/catalog';
import type { OrderStatus } from 'interfaces/managed-orders';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import { toMoney, toProductType } from 'queries/catalog/catalog.transformer';
import { toPickupPoint } from 'queries/pickup-points/pickup-points.transformer';

const CUSTOMER_ORDERS_PAGE_SIZE = 20;

export interface CustomerOrderSummary {
  reservationCode: string;
  createdAt: string;
  status: OrderStatus;
  pickupPointName: string;
  /** Quién lo recoge. */
  pickupFullName: string;
  total: Money;
  itemsQuantity: number;
  lines: { name: LocalizedText; quantity: number }[];
}

export interface CustomerOrderPage {
  pageIndex: number;
  totalCount: number;
  totalPages: number;
  items: CustomerOrderSummary[];
}

export interface CustomerOrderPerson {
  /** Para repetir el pedido; null si se hizo antes de que hubiera contactos. */
  contactId: string | null;
  fullName: string;
  nationalIdMasked: string;
  phone: string;
}

export interface CustomerOrder {
  reservationCode: string;
  status: OrderStatus;
  createdAt: string;
  paidAt: string | null;
  pickupAvailableFrom: string | null;
  deliveredAt: string | null;
  cancelledAt: string | null;
  contractNumber: string;
  pickupPoint: PickupPoint | null;
  /** Más de 72 horas listo sin que nadie lo recoja. */
  isNotCollected: boolean;
  /** Cilindros vacíos que hay que llevar, uno por recarga. */
  emptyCylinders: number;
  pickupPerson: CustomerOrderPerson;
  /** Quien va en su lugar; null si va la propia persona. */
  messenger: CustomerOrderPerson | null;
  lines: {
    slug: string;
    type: ProductType;
    name: LocalizedText;
    quantity: number;
    unitPrice: Money;
    lineTotal: Money;
  }[];
  total: Money;
  /** Lo ya devuelto y lo que falta por devolver si se cancela. */
  refunded: Money;
  refundable: Money;
  /** Pendiente de pago, y aquí se puede pagar en línea. */
  canPay: boolean;
  /** Hasta cuándo espera el pago; después se cancela solo. */
  paymentDueAt: string | null;
  /** Pagado y sin entregar: tiene su QR de recogida. */
  hasPickupCode: boolean;
  timeline: { occurredAt: string; status: OrderStatus | null }[];
}

const toCustomerOrderPage = (dto: Schemas['OrderSummaryPage']): CustomerOrderPage => ({
  pageIndex: dto.pageIndex,
  totalCount: dto.totalCount,
  totalPages: dto.totalPages,
  items: dto.items.map((item) => ({
    reservationCode: item.reservationCode,
    createdAt: item.createdAt,
    status: item.status,
    pickupPointName: item.pickupPointName,
    pickupFullName: item.pickupFullName,
    total: toMoney(item.total),
    itemsQuantity: item.itemsQuantity,
    lines: item.lines.map(({ name, itemsQuantity }) => ({ name, quantity: itemsQuantity })),
  })),
});

const toCustomerOrder = (dto: Schemas['OrderDetailDto']): CustomerOrder => ({
  reservationCode: dto.reservationCode,
  status: dto.status,
  createdAt: dto.createdAt,
  paidAt: dto.paidAt ?? null,
  pickupAvailableFrom: dto.pickupAvailableFrom ?? null,
  deliveredAt: dto.deliveredAt ?? null,
  cancelledAt: dto.cancelledAt ?? null,
  contractNumber: dto.contract.contractNumber,
  pickupPoint: dto.pickupPoint ? toPickupPoint(dto.pickupPoint) : null,
  isNotCollected: dto.isNotCollected,
  emptyCylinders: dto.expectedReturnedCylindersQuantity,
  pickupPerson: dto.pickupPerson,
  messenger: dto.messenger ?? null,
  lines: dto.lines.map((line) => ({
    slug: line.slug,
    type: toProductType(line.type),
    name: line.name,
    quantity: line.itemsQuantity,
    unitPrice: toMoney(line.unitPrice),
    lineTotal: toMoney(line.lineTotal),
  })),
  total: toMoney(dto.total),
  refunded: toMoney(dto.refunded),
  refundable: toMoney(dto.refundable),
  canPay: dto.canRetryPayment,
  paymentDueAt: dto.paymentDueAt ?? null,
  hasPickupCode: dto.hasPickupCode,
  timeline: dto.timeline.map((event) => ({
    occurredAt: event.occurredAt,
    status: event.status ?? null,
  })),
});

/** Los dos listados de «Mis pedidos»: lo que está en marcha y lo ya entregado, cancelado o devuelto. */
export type CustomerOrderList = 'pending' | 'history';

/** GET ~/orders: un listado de la cuenta, los más antiguos primero; sin listado, todos y los más recientes primero. */
export const useCustomerOrders = (pageIndex: number, enabled = true, list?: CustomerOrderList) =>
  useQuery({
    queryKey: ['customer', 'orders', list ?? 'all', pageIndex],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['OrderSummaryPage']>('/orders', {
        params: {
          pageIndex,
          pageSize: CUSTOMER_ORDERS_PAGE_SIZE,
          ...(list && { isClosed: list === 'history', oldestFirst: true }),
        },
      });
      return toCustomerOrderPage(data);
    },
    placeholderData: keepPreviousData,
    enabled,
  });

/** GET ~/orders/{código}: un pedido de la cuenta. */
export const useCustomerOrder = (reservationCode: string, enabled = true) =>
  useQuery({
    queryKey: ['customer', 'orders', 'detail', reservationCode],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['OrderDetailDto']>(
        `/orders/${encodeURIComponent(reservationCode)}`,
      );
      return toCustomerOrder(data);
    },
    enabled,
    retry: false,
  });

export interface PickupCode {
  /** El QR, listo para el src de una imagen. */
  qrImage: string;
  verificationCode: string;
}

/** GET ~/orders/{código}/pickup-code: el QR para recoger un pedido pagado. */
export const usePickupCode = (reservationCode: string) =>
  useQuery({
    queryKey: ['customer', 'orders', 'pickup-code', reservationCode],
    queryFn: async (): Promise<PickupCode> => {
      const { data } = await apiClient.get<Schemas['PickupCodeDto']>(
        `/orders/${encodeURIComponent(reservationCode)}/pickup-code`,
      );
      return {
        qrImage: `data:image/svg+xml,${encodeURIComponent(data.qrSvg)}`,
        verificationCode: data.verificationCode,
      };
    },
  });
