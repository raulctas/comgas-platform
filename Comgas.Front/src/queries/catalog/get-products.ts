import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/** GET ~/products: servicios activos con su precio. */
export const getProducts = async () => {
  const { data } = await apiClient.get<Schemas['ProductDto'][]>('/products');
  return data;
};

/** GET ~/products/{slug}: un servicio por su slug (404 si no existe o no está activo). */
export const getProduct = async (slug: string) => {
  const { data } = await apiClient.get<Schemas['ProductDto']>(
    `/products/${encodeURIComponent(slug)}`,
  );
  return data;
};
