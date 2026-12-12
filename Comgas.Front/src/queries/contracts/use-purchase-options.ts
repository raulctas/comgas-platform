import { useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import { toPurchaseOptions } from './purchase-options.transformer';

/** GET ~/contracts/{contractNumber}/purchase-options: 404 si no existe, 409 si no está activo. */
export const getPurchaseOptions = async (contractNumber: string) => {
  const { data } = await apiClient.get<Schemas['ContractPurchaseOptionsDto']>(
    `/contracts/${encodeURIComponent(contractNumber)}/purchase-options`,
  );
  return data;
};

/** Se piden cada vez que se entra en la compra (staleTime 0): pueden cambiar con otra compra. */
export const usePurchaseOptions = (contractNumber: string | undefined) =>
  useQuery({
    queryKey: queryKeys.contracts.purchaseOptions(contractNumber ?? ''),
    queryFn: async () => toPurchaseOptions(await getPurchaseOptions(contractNumber!)),
    enabled: Boolean(contractNumber),
    staleTime: 0,
  });
