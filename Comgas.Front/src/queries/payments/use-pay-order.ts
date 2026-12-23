import { useMutation } from '@tanstack/react-query';
import { useNavigate } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/**
 * POST ~/orders/{código}/payments: empieza un pago y lleva a la página de la pasarela. La
 * simulada es una página de esta web (una ruta); una de verdad, una dirección completa.
 */
export const usePayOrder = () => {
  const navigate = useNavigate();
  return useMutation({
    mutationFn: async (reservationCode: string) => {
      const { data } = await apiClient.post<Schemas['PaymentRedirectDto']>(
        `/orders/${encodeURIComponent(reservationCode)}/payments`,
      );
      return data.url;
    },
    onSuccess: (url) => {
      if (url.startsWith('/')) {
        navigate(url);
      } else {
        window.location.assign(url);
      }
    },
  });
};
