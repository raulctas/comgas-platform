import { useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import { toPurchaseOptions } from './purchase-options.transformer';

/**
 * GET ~/purchase-options: 409 si el servicio del cliente está suspendido; sin sesión, las de una primera compra. Se
 * piden cada vez que se entra en la compra (staleTime 0): pueden cambiar con otra compra.
 */
export const usePurchaseOptions = (userId: string | null) =>
  useQuery({
    queryKey: queryKeys.purchaseOptions.of(userId),
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['PurchaseOptionsDto']>('/purchase-options');
      return toPurchaseOptions(data);
    },
    staleTime: 0,
  });
