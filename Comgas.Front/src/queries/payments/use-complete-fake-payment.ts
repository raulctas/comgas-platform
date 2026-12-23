import { useMutation, useQueryClient } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';

/** PUT ~/fake-payments/{id}/result: aprueba o rechaza un pago en la pasarela simulada. */
export const useCompleteFakePayment = (paymentId: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (succeeded: boolean) => {
      await apiClient.put(`/fake-payments/${encodeURIComponent(paymentId)}/result`, { succeeded });
    },
    onSuccess: () => client.invalidateQueries({ queryKey: ['customer', 'orders'] }),
  });
};
