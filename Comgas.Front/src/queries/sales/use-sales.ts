import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import type {
  PointSales,
  SalesFigures,
  SalesPeriodUnit,
  SalesQuota,
  SalesQuotaChange,
  SalesStatistics,
} from 'interfaces/sales';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import { toMoney } from 'queries/catalog/catalog.transformer';

const QUOTAS_KEY = ['management', 'sales-quotas'];

const toSalesQuota = (dto: Schemas['SalesQuotaDto']): SalesQuota => ({
  pointId: dto.pickupPointId,
  pointName: dto.pickupPointName,
  provinceName: dto.provinceName,
  isPointActive: dto.isPickupPointActive,
  productId: dto.productId,
  productName: dto.productName,
  available: dto.availableQuantity ?? null,
  awaitingPayment: dto.awaitingPaymentQuantity,
  sold: dto.soldQuantity,
  backOnSaleOn: dto.backOnSaleOn ?? null,
  rowVersion: dto.rowVersion ?? null,
});

const toSalesQuotaChange = (dto: Schemas['SalesQuotaChangeDto']): SalesQuotaChange => ({
  id: dto.salesQuotaChangeId,
  pointName: dto.pickupPointName,
  productName: dto.productName,
  changedAt: dto.changedAt,
  authorName: dto.authorName ?? null,
  from: dto.quantityFrom ?? null,
  to: dto.quantityTo,
  backOnSaleOn: dto.backOnSaleOn ?? null,
});

const toPointSales = (dto: Schemas['PickupPointSalesDto']): PointSales => ({
  pointId: dto.pickupPointId,
  pointName: dto.pickupPointName,
  provinceName: dto.provinceName,
  orders: dto.ordersQuantity,
  amount: toMoney(dto.amount),
  products: dto.products.map(({ productId, productName, quantity }) => ({
    productId,
    name: productName,
    quantity,
  })),
});

/** GET ~/management/sales-quotas: cada producto en venta de cada punto (dirección y administradores). */
export const useSalesQuotas = () =>
  useQuery({
    queryKey: [...QUOTAS_KEY, 'list'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['SalesQuotaDto'][]>('/management/sales-quotas');
      return data.map(toSalesQuota);
    },
    // Cambia con cada compra, y para guardarlo hace falta su versión actual.
    staleTime: 0,
  });

/** GET ~/management/sales-quotas/changes: los últimos cambios, los más recientes primero. */
export const useSalesQuotaChanges = () =>
  useQuery({
    queryKey: [...QUOTAS_KEY, 'changes'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['SalesQuotaChangeDto'][]>(
        '/management/sales-quotas/changes',
      );
      return data.map(toSalesQuotaChange);
    },
  });

/** PUT ~/management/sales-quotas/{punto}/{producto}. Al terminar, bien o mal, se vuelven a pedir. */
export const useSetSalesQuota = ({ pointId, productId, rowVersion }: SalesQuota) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: { availableQuantity: number; backOnSaleOn: string | null }) => {
      const command: Schemas['SetSalesQuotaCommand'] = { ...input, rowVersion };
      await apiClient.put(`/management/sales-quotas/${pointId}/${productId}`, command);
    },
    onSettled: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: QUOTAS_KEY }),
        client.invalidateQueries({ queryKey: queryKeys.pickupPoints.all }),
      ]),
  });
};

/** GET ~/management/sales: lo vendido en cada punto en los últimos días, o desde el principio. */
export const usePointSales = (days?: number) =>
  useQuery({
    queryKey: ['management', 'sales', days ?? 'all'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['PickupPointSalesDto'][]>('/management/sales', {
        params: { days },
      });
      return data.map(toPointSales);
    },
  });

const toFigures = (dto: Schemas['SalesFiguresDto']): SalesFigures => ({
  orders: dto.ordersQuantity,
  units: dto.unitsQuantity,
  amount: toMoney(dto.amount),
});

/** GET ~/management/sales/statistics: las últimas semanas o meses, en un punto o en todos. */
export const useSalesStatistics = (unit: SalesPeriodUnit, periods: number, pointId: string) =>
  useQuery({
    queryKey: ['management', 'sales', 'statistics', unit, periods, pointId],
    queryFn: async (): Promise<SalesStatistics> => {
      const { data } = await apiClient.get<Schemas['SalesStatisticsDto']>(
        '/management/sales/statistics',
        { params: { unit, periods, pickupPointId: pointId || undefined } },
      );
      return {
        periods: data.periods.map(({ startsOn, figures }) => ({
          startsOn,
          figures: toFigures(figures),
        })),
        total: toFigures(data.total),
        previous: toFigures(data.previous),
        products: data.products.map(({ productId, productName, quantity, previousQuantity }) => ({
          productId,
          name: productName,
          quantity,
          previous: previousQuantity,
        })),
      };
    },
    placeholderData: keepPreviousData,
  });
