import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/** La ficha de un contrato, tal como la da la API. */
export type ManagedContract = Schemas['ManagedContractDto'];
export type ContractCorrection = Schemas['UpdateContractCommand'];

const keyOf = (contractNumber: string) => ['management', 'contracts', contractNumber];
const pathOf = (contractNumber: string) =>
  `/management/contracts/${encodeURIComponent(contractNumber)}`;

/** GET ~/management/contracts/{contractNumber}. */
export const useManagedContract = (contractNumber: string) =>
  useQuery({
    queryKey: keyOf(contractNumber),
    queryFn: async () => (await apiClient.get<ManagedContract>(pathOf(contractNumber))).data,
    // Para corregirlo hace falta su versión actual.
    staleTime: 0,
  });

/** Al terminar, bien o mal, se vuelve a pedir la ficha, y el listado de clientes. */
const useRefresh = (contractNumber: string) => {
  const client = useQueryClient();
  return () =>
    Promise.all(
      [keyOf(contractNumber), ['management', 'customers']].map((queryKey) =>
        client.invalidateQueries({ queryKey }),
      ),
    );
};

/** PUT ~/management/contracts/{contractNumber}. 409 si otra persona lo cambió antes. */
export const useUpdateContract = (contractNumber: string) =>
  useMutation({
    mutationFn: async (command: ContractCorrection) => {
      await apiClient.put(pathOf(contractNumber), command);
    },
    onSettled: useRefresh(contractNumber),
  });

/** POST ~/management/contracts/{contractNumber}/status-changes: suspende o reactiva. */
export const useChangeContractStatus = (contractNumber: string) =>
  useMutation({
    mutationFn: async (command: Schemas['ChangeContractStatusCommand']) => {
      await apiClient.post(`${pathOf(contractNumber)}/status-changes`, command);
    },
    onSettled: useRefresh(contractNumber),
  });
