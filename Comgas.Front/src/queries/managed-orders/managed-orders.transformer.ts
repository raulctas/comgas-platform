import type {
  ManagedOrder,
  ManagedOrderPage,
  OrderStatusCount,
  PickupVerification,
} from 'interfaces/managed-orders';
import type { Schemas } from 'libs/api/schemas';
import { toMoney, toProductType } from 'queries/catalog/catalog.transformer';

export const toManagedOrderPage = (dto: Schemas['ManagedOrderSummaryPage']): ManagedOrderPage => ({
  pageIndex: dto.pageIndex,
  totalCount: dto.totalCount,
  totalPages: dto.totalPages,
  items: dto.items.map((item) => ({
    reservationCode: item.reservationCode,
    status: item.status,
    createdAt: item.createdAt,
    paidAt: item.paidAt ?? null,
    pickupAvailableFrom: item.pickupAvailableFrom ?? null,
    contractNumber: item.contractNumber,
    holderFullName: item.holderFullName,
    pickupFullName: item.pickupFullName,
    pickupPhone: item.pickupPhone,
    pickupPointName: item.pickupPointName,
    productsSummary: item.productsSummary,
    total: toMoney(item.total),
    isNotCollected: item.isNotCollected,
    isDelayed: item.isDelayed,
    statusSince: item.statusSince,
    lastContact: item.lastContact ?? null,
    isTest: item.isTest,
    pendingRefund: item.pendingRefund ? toMoney(item.pendingRefund) : null,
    allowedStatuses: item.allowedStatuses,
    rowVersion: item.rowVersion,
  })),
});

export const toOrderStatusCounts = (dto: Schemas['OrderStatusCountDto'][]): OrderStatusCount[] =>
  dto.map((item) => ({
    status: item.status,
    orders: item.ordersQuantity,
    notCollected: item.notCollectedQuantity,
    delayed: item.delayedQuantity,
    refundPending: item.refundPendingQuantity,
  }));

export const toManagedOrder = (dto: Schemas['ManagedOrderDetailDto']): ManagedOrder => ({
  reservationCode: dto.reservationCode,
  status: dto.status,
  createdAt: dto.createdAt,
  paidAt: dto.paidAt ?? null,
  pickupAvailableFrom: dto.pickupAvailableFrom ?? null,
  deliveredAt: dto.deliveredAt ?? null,
  cancelledAt: dto.cancelledAt ?? null,
  isNotCollected: dto.isNotCollected,
  isDelayed: dto.isDelayed,
  statusSince: dto.statusSince,
  contractNumber: dto.contract.contractNumber,
  holder: {
    fullName: dto.holder.holderFullName,
    phone: dto.holder.phone,
    email: dto.holder.email,
  },
  payer: {
    fullName: dto.fullPayer.fullName,
    email: dto.fullPayer.email,
    phone: dto.fullPayer.phone ?? null,
    countryId: dto.fullPayer.countryId,
  },
  pickupPerson: dto.fullPickupPerson,
  messenger: dto.fullMessenger ?? null,
  pickupPoint: dto.pickupPoint
    ? {
        name: dto.pickupPoint.name,
        address: dto.pickupPoint.address,
        municipalityName: dto.pickupPoint.municipalityName,
      }
    : null,
  lines: dto.lines.map((line) => ({
    slug: line.slug,
    type: toProductType(line.type),
    name: line.name,
    quantity: line.itemsQuantity,
    unitPrice: toMoney(line.unitPrice),
    lineTotal: toMoney(line.lineTotal),
  })),
  subtotal: toMoney(dto.subtotal),
  total: toMoney(dto.total),
  timeline: dto.timeline.map((event) => ({
    occurredAt: event.occurredAt,
    isNote: event.type === 'Note',
    isContact: event.type === 'ContactAttempt',
    isNotCollected: event.type === 'NotCollected',
    isCylinderReplaced: event.type === 'CylinderReplaced',
    isRefund: event.type === 'Refund',
    status: event.status ?? null,
    note: event.note ?? null,
    author: event.createdByName ?? null,
  })),
  contacts: dto.contactAttempts.map((contact) => ({
    occurredAt: contact.occurredAt,
    channel: contact.channel,
    result: contact.result,
    note: contact.note ?? null,
    author: contact.createdByName ?? null,
  })),
  allowedStatuses: dto.allowedStatuses,
  canBeCancelled: dto.canBeCancelled,
  isTest: dto.isTest,
  refunded: toMoney(dto.refunded),
  refundable: toMoney(dto.refundable),
  replaceableCylinders: dto.replaceableCylinders,
  rowVersion: dto.rowVersion,
});

export const toPickupVerification = (
  dto: Schemas['PickupVerificationDto'],
): PickupVerification => ({
  order: toManagedOrder(dto.order),
  cylindersToDeliver: dto.cylindersToDeliverQuantity,
  cylindersToReturn: dto.order.expectedReturnedCylindersQuantity,
  heldCylinders: dto.heldCylinders,
});
