import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import type { ManagedProduct, ProductChange } from 'interfaces/managed-products';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import { toMoney, toProductType } from 'queries/catalog/catalog.transformer';

const PRODUCTS_KEY = ['management', 'products'];

const toManagedProduct = (dto: Schemas['ManagedProductDto']): ManagedProduct => ({
  productId: dto.productId,
  slug: dto.slug,
  name: dto.name,
  description: dto.description,
  type: toProductType(dto.type),
  price: toMoney(dto.price),
  isActive: dto.isActive,
  rowVersion: dto.rowVersion,
});

const toProductChange = (dto: Schemas['ProductChangeDto']): ProductChange => ({
  id: dto.productChangeId,
  name: dto.productName,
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
 * Un cambio en los productos. Al terminar, bien o mal, se vuelven a pedir: si otra persona lo cambió
 * antes (409), así se ve cómo está ahora.
 */
const useProductMutation = <Input>(mutationFn: (input: Input) => Promise<unknown>) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn,
    onSettled: () =>
      Promise.all([
        client.invalidateQueries({ queryKey: PRODUCTS_KEY }),
        client.invalidateQueries({ queryKey: queryKeys.catalog.all }),
      ]),
  });
};

/** PUT ~/management/products/{id}: precio y si se vende. */
export const useUpdateProduct = (productId: string) =>
  useProductMutation((input: Schemas['UpdateProductCommand']) =>
    apiClient.put(`/management/products/${productId}`, input),
  );

/** POST ~/management/products. */
export const useCreateProduct = () =>
  useProductMutation((input: Schemas['CreateProductCommand']) =>
    apiClient.post('/management/products', input),
  );

/** PUT ~/management/products/{id}/texts: nombre y descripción. */
export const useUpdateProductTexts = (productId: string) =>
  useProductMutation((input: Schemas['UpdateProductTextsCommand']) =>
    apiClient.put(`/management/products/${productId}/texts`, input),
  );

/** DELETE ~/management/products/{id}. */
export const useDeleteProduct = (productId: string) =>
  useProductMutation(() => apiClient.delete(`/management/products/${productId}`));
