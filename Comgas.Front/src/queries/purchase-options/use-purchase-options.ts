import { keepPreviousData, useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import { toPurchaseOptions } from './purchase-options.transformer';

/**
 * GET ~/purchase-options: 409 si el servicio del cliente está suspendido; sin sesión, las de una primera compra. `isBusiness` solo cuenta antes
 * de la primera compra. Se piden cada vez que se entra en la compra (staleTime 0): pueden cambiar con otra compra.
 */
export const usePurchaseOptions = (isBusiness: boolean, userId: string | null) =>
  useQuery({
    queryKey: queryKeys.purchaseOptions.of(isBusiness, userId),
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['PurchaseOptionsDto']>('/purchase-options', {
        params: { isBusiness },
      });
      return toPurchaseOptions(data);
    },
    placeholderData: keepPreviousData,
    staleTime: 0,
  });
