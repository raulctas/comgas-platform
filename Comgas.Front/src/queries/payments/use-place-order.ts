import { useMutation, useQueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

export type PlaceOrderInput = Schemas['PlaceOrderCommand'];

/** POST ~/orders: crea el pedido, pendiente de pago. Con la misma clave de idempotencia devuelve el mismo. */
export const usePlaceOrder = () => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: PlaceOrderInput) => {
      const { data } = await apiClient.post<Schemas['PlacedOrderDto']>('/orders', input);
      return data.reservationCode;
    },
    onSuccess: () => {
      void client.invalidateQueries({ queryKey: ['customer', 'orders'] });
      void client.invalidateQueries({ queryKey: queryKeys.purchaseOptions.all });
    },
  });
};
