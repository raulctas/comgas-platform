import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';

export interface AccountContract {
  contractNumber: string;
  segment: 'Family' | 'Business';
  businessName: string | null;
  holderFullName: string;
  municipalityName: string;
  provinceName: string;
  status: 'Active' | 'Suspended' | 'Terminated';
  heldCylindersQuantity: number;
  createdAt: string;
}

const ACCOUNT_CONTRACTS_KEY = ['accounts', 'me', 'contracts'];

/** GET ~/accounts/me/contracts. */
export const useAccountContracts = () =>
  useQuery({
    queryKey: ACCOUNT_CONTRACTS_KEY,
    queryFn: async () => (await apiClient.get<AccountContract[]>('/accounts/me/contracts')).data,
  });

/** POST ~/accounts/me/contracts: añade un contrato existente con su número y el carné del titular. */
export const useLinkAccountContract = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: { contractNumber: string; nationalId: string }) =>
      (await apiClient.post<AccountContract>('/accounts/me/contracts', input)).data,
    onSuccess: () => client.invalidateQueries({ queryKey: ACCOUNT_CONTRACTS_KEY }),
  });
};
