import { keepPreviousData, useQuery } from '@tanstack/react-query';

import { ORDER_STATUSES_BY_TAB, type OrdersTab } from 'interfaces/managed-orders';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import { toManagedOrder, toManagedOrderPage } from './managed-orders.transformer';

export const MANAGED_ORDERS_PAGE_SIZE = 20;

/** GET ~/management/orders: los pedidos de la pestaña, los más recientes primero. */
export const useManagedOrders = (tab: OrdersTab, pageIndex: number) =>
  useQuery({
    queryKey: ['management', 'orders', tab, pageIndex],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ManagedOrderSummaryPage']>(
        '/management/orders',
        {
          params: {
            statuses: ORDER_STATUSES_BY_TAB[tab],
            pageIndex,
            pageSize: MANAGED_ORDERS_PAGE_SIZE,
            sortBy: 'CreatedAt',
            sortDirection: 'Desc',
          },
          paramsSerializer: { indexes: null },
        },
      );
      return toManagedOrderPage(data);
    },
    placeholderData: keepPreviousData,
  });

/** GET ~/management/orders/{código}: la ficha completa. */
export const useManagedOrder = (reservationCode: string) =>
  useQuery({
    queryKey: ['management', 'orders', 'detail', reservationCode],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}`,
      );
      return toManagedOrder(data);
    },
  });
