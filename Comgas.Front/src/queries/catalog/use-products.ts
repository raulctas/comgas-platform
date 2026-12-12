import { useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';

import { toProduct } from './catalog.transformer';
import { getProduct, getProducts } from './get-products';

/** El catálogo cambia poco: se guarda 10 minutos. */
const CATALOG_STALE_TIME = 10 * 60_000;

export const useProducts = () =>
  useQuery({
    queryKey: queryKeys.catalog.products(),
    queryFn: async () => (await getProducts()).map(toProduct),
    staleTime: CATALOG_STALE_TIME,
  });

export const useProduct = (slug: string | undefined) =>
  useQuery({
    queryKey: queryKeys.catalog.product(slug ?? ''),
    queryFn: async () => toProduct(await getProduct(slug!)),
    enabled: Boolean(slug),
    staleTime: CATALOG_STALE_TIME,
  });
