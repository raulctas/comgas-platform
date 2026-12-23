import { useMutation, useQueryClient } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import type { ContractCommand } from 'libs/validation';
import { ACCOUNT_CONTRACTS_KEY } from 'queries/account-contracts';

export type CreateContractInput = ContractCommand & {
  languageCode: Schemas['LanguageCode'];
  /** La misma clave en cada reintento del mismo formulario: la API devuelve el mismo contrato. */
  idempotencyKey: string;
};

/** POST ~/contracts: 201 con el número; 400 con code si algo no cuadra (MunicipalityNotActive, Validation...). */
export const createContract = async (input: CreateContractInput) => {
  const { data } = await apiClient.post<Schemas['ContractCreatedDto']>('/contracts', input);
  return data;
};

export const useCreateContract = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: createContract,
    // Se olvidan los contratos que había: la compra espera a la lista con el nuevo.
    onSuccess: () => client.removeQueries({ queryKey: ACCOUNT_CONTRACTS_KEY }),
  });
};
