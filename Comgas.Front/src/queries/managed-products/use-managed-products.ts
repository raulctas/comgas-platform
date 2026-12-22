import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import type { ManagedProduct, ProductChange } from 'interfaces/managed-products';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import { toMoney } from 'queries/catalog/catalog.transformer';

const PRODUCTS_KEY = ['management', 'products'];

const toManagedProduct = (dto: Schemas['ManagedProductDto']): ManagedProduct => ({
  productId: dto.productId,
  slug: dto.slug,
  price: toMoney(dto.price),
  isActive: dto.isActive,
  rowVersion: dto.rowVersion,
});

const toProductChange = (dto: Schemas['ProductChangeDto']): ProductChange => ({
  id: dto.productChangeId,
  slug: dto.productSlug,
  changedAt: dto.changedAt,
  authorName: dto.authorName ?? null,
  price:
    dto.priceFrom && dto.priceTo
      ? { from: toMoney(dto.priceFrom), to: toMoney(dto.priceTo) }
      : null,
  isActiveTo: dto.isActiveTo ?? null,
});

/** GET ~/management/products: todos, también los que no se venden (solo administradores). */
export const useManagedProducts = () =>
  useQuery({
    queryKey: [...PRODUCTS_KEY, 'list'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ManagedProductDto'][]>('/management/products');
      return data.map(toManagedProduct);
    },
  });

/** GET ~/management/products/changes: los últimos cambios, los más recientes primero. */
export const useProductChanges = () =>
  useQuery({
    queryKey: [...PRODUCTS_KEY, 'changes'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ProductChangeDto'][]>(
        '/management/products/changes',
      );
      return data.map(toProductChange);
    },
  });

/**
 * PUT ~/management/products/{id}. Al terminar, bien o mal, se vuelven a pedir los productos: si otra
 * persona lo cambió antes (409), así se ve cómo está ahora.
 */
export const useUpdateProduct = (productId: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: Schemas['UpdateProductCommand']) => {
      await apiClient.put(`/management/products/${productId}`, input);
    },
    onSettled: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: PRODUCTS_KEY }),
        client.invalidateQueries({ queryKey: queryKeys.catalog.all }),
      ]),
  });
};
