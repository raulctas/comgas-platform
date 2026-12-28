import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import {
  ORDER_STATUSES_BY_TAB,
  type OrdersFilter,
  type OrderStatus,
  type OrdersTab,
} from 'interfaces/managed-orders';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import {
  toManagedOrder,
  toManagedOrderPage,
  toOrderStatusCounts,
  toPickupVerification,
} from './managed-orders.transformer';

const MANAGED_ORDERS_PAGE_SIZE = 20;

/** Los que se muestran en cada lista del inicio. */
const DASHBOARD_ORDERS = 5;

type OrdersParams = {
  statuses?: OrderStatus[];
  isNotCollected?: boolean;
  isDelayed?: boolean;
  isRefundPending?: boolean;
  search?: string;
  pickupPointId?: string;
  pageIndex: number;
  pageSize: number;
  sortBy: 'CreatedAt' | 'PaidAt';
  sortDirection: 'Asc' | 'Desc';
};

const getOrders = async (params: OrdersParams) => {
  const { data } = await apiClient.get<Schemas['ManagedOrderSummaryPage']>('/management/orders', {
    params,
    paramsSerializer: { indexes: null },
  });
  return toManagedOrderPage(data);
};

export interface ManagedOrdersFilters {
  tab: OrdersTab;
  filter?: OrdersFilter;
  search?: string;
  pickupPointId?: string;
  pageIndex: number;
}

/** GET ~/management/orders: los pedidos de la pestaña, los más recientes primero. */
export const useManagedOrders = ({
  tab,
  filter,
  search,
  pickupPointId,
  pageIndex,
}: ManagedOrdersFilters) =>
  useQuery({
    queryKey: [
      'management',
      'orders',
      tab,
      filter ?? null,
      search ?? null,
      pickupPointId ?? null,
      pageIndex,
    ],
    queryFn: () => {
      const isNotCollected = filter === 'NotCollected' || undefined;
      const isDelayed = filter === 'Delayed' || undefined;
      const isRefundPending = filter === 'RefundPending' || undefined;
      const status = ORDER_STATUSES_BY_TAB[tab].find((item) => item === filter);
      return getOrders({
        statuses: isNotCollected
          ? ['ReadyForPickup']
          : status
            ? [status]
            : ORDER_STATUSES_BY_TAB[tab],
        isNotCollected,
        isDelayed,
        isRefundPending,
        search: search || undefined,
        pickupPointId: pickupPointId || undefined,
        pageIndex,
        pageSize: MANAGED_ORDERS_PAGE_SIZE,
        sortBy: 'CreatedAt',
        sortDirection: 'Desc',
      });
    },
    placeholderData: keepPreviousData,
  });

/** Los últimos pedidos, en cualquier estado. */
export const useLatestOrders = () =>
  useQuery({
    queryKey: ['management', 'orders', 'latest'],
    queryFn: () =>
      getOrders({
        pageIndex: 0,
        pageSize: DASHBOARD_ORDERS,
        sortBy: 'CreatedAt',
        sortDirection: 'Desc',
      }),
  });

/** Los que llevan más de 72 horas sin recoger, primero los que se pagaron antes. */
export const useNotCollectedOrders = () =>
  useQuery({
    queryKey: ['management', 'orders', 'not-collected'],
    queryFn: () =>
      getOrders({
        statuses: ['ReadyForPickup'],
        isNotCollected: true,
        pageIndex: 0,
        pageSize: DASHBOARD_ORDERS,
        sortBy: 'PaidAt',
        sortDirection: 'Asc',
      }),
  });

/** Los que llevan más de 48 horas pagados o en almacén, primero los que se pagaron antes. */
export const useDelayedOrders = () =>
  useQuery({
    queryKey: ['management', 'orders', 'delayed'],
    queryFn: () =>
      getOrders({
        isDelayed: true,
        pageIndex: 0,
        pageSize: DASHBOARD_ORDERS,
        sortBy: 'PaidAt',
        sortDirection: 'Asc',
      }),
  });

/** Los cancelados con dinero por devolver, primero los que se pagaron antes. */
export const usePendingRefundOrders = () =>
  useQuery({
    queryKey: ['management', 'orders', 'refund-pending'],
    queryFn: () =>
      getOrders({
        isRefundPending: true,
        pageIndex: 0,
        pageSize: DASHBOARD_ORDERS,
        sortBy: 'PaidAt',
        sortDirection: 'Asc',
      }),
  });

/** GET ~/management/orders/pickup-points: todos los puntos, también los cerrados; para un gestor, los suyos. */
export const useOrderPickupPoints = () =>
  useQuery({
    queryKey: ['management', 'order-pickup-points'],
    queryFn: async () =>
      (await apiClient.get<Schemas['OrderPickupPointDto'][]>('/management/orders/pickup-points'))
        .data,
  });

/** GET ~/management/orders/status-counts: cuántos pedidos hay en cada estado. */
export const useOrderStatusCounts = () =>
  useQuery({
    queryKey: ['management', 'orders', 'status-counts'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['OrderStatusCountDto'][]>(
        '/management/orders/status-counts',
      );
      return toOrderStatusCounts(data);
    },
  });

const detailKey = (reservationCode: string) => ['management', 'orders', 'detail', reservationCode];

/** GET ~/management/orders/{código}: la ficha completa. */
export const useManagedOrder = (reservationCode: string) =>
  useQuery({
    queryKey: detailKey(reservationCode),
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}`,
      );
      return toManagedOrder(data);
    },
  });

/**
 * POST ~/management/orders/{código}/status-changes. Al terminar, bien o mal, se vuelven a pedir los
 * pedidos: si otra persona lo cambió antes (409), así se ve cómo está ahora.
 */
export const useChangeOrderStatus = (reservationCode: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: Schemas['ChangeOrderStatusCommand']) => {
      const { data } = await apiClient.post<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}/status-changes`,
        input,
      );
      return toManagedOrder(data);
    },
    onSuccess: (order) => client.setQueryData(detailKey(reservationCode), order),
    onSettled: () => client.invalidateQueries({ queryKey: ['management', 'orders'] }),
  });
};

/** POST ~/management/orders/{código}/notes: solo cambia la ficha; el listado no enseña las notas. */
export const useAddOrderNote = (reservationCode: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (note: string) => {
      const { data } = await apiClient.post<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}/notes`,
        { note } satisfies Schemas['AddOrderNoteCommand'],
      );
      return toManagedOrder(data);
    },
    onSuccess: (order) => client.setQueryData(detailKey(reservationCode), order),
  });
};

/** POST ~/management/orders/{código}/contact-attempts: el listado enseña el último, así que también se pide otra vez. */
export const useRegisterContact = (reservationCode: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: Schemas['RegisterOrderContactAttemptCommand']) => {
      const { data } = await apiClient.post<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}/contact-attempts`,
        input,
      );
      return toManagedOrder(data);
    },
    onSuccess: (order) => {
      client.setQueryData(detailKey(reservationCode), order);
      return client.invalidateQueries({ queryKey: ['management', 'orders'] });
    },
  });
};

/** El contenido del QR o, si se teclea, el código corto. */
export type PickupCredentials = Pick<
  Schemas['RegisterOrderDeliveryCommand'],
  'pickupCode' | 'verificationCode'
>;

/** POST ~/management/pickup-codes/verifications: de qué pedido es el código. No cambia nada. */
export const useVerifyPickupCode = () =>
  useMutation({
    mutationFn: async (input: PickupCredentials & { reservationCode?: string }) => {
      const { data } = await apiClient.post<Schemas['PickupVerificationDto']>(
        '/management/pickup-codes/verifications',
        input,
      );
      return toPickupVerification(data);
    },
  });

/** POST ~/management/orders/{código}/deliveries. */
export const useDeliverOrder = (reservationCode: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: Schemas['RegisterOrderDeliveryCommand']) => {
      const { data } = await apiClient.post<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}/deliveries`,
        input,
      );
      return toManagedOrder(data);
    },
    onSuccess: (order) => {
      client.setQueryData(detailKey(reservationCode), order);
      return client.invalidateQueries({ queryKey: ['management'] });
    },
  });
};

/** Una acción sobre un pedido que devuelve su ficha. Si falla, se ve cómo está ahora. */
const useOrderAction = <Input>(reservationCode: string, action: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: Input) => {
      const { data } = await apiClient.post<Schemas['ManagedOrderDetailDto']>(
        `/management/orders/${encodeURIComponent(reservationCode)}/${action}`,
        input,
      );
      return toManagedOrder(data);
    },
    onSuccess: (order) => client.setQueryData(detailKey(reservationCode), order),
    onError: () => client.invalidateQueries({ queryKey: detailKey(reservationCode) }),
  });
};

export const useReplaceCylinder = (reservationCode: string) =>
  useOrderAction<Schemas['ReplaceDeliveredCylinderCommand']>(
    reservationCode,
    'cylinder-replacements',
  );

export const useCancelOrder = (reservationCode: string) =>
  useOrderAction<Schemas['CancelOrderCommand']>(reservationCode, 'cancellations');

/** Solo administradores. */
export const useRefundOrder = (reservationCode: string) =>
  useOrderAction<Schemas['RefundOrderCommand']>(reservationCode, 'refunds');
