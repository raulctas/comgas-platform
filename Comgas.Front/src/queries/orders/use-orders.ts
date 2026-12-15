import { useMutation, useQuery } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/** Cabecera con el token de acceso del pedido (enlace de seguimiento). */
export const ORDER_ACCESS_TOKEN_HEADER = 'X-Order-Access-Token';

export type PlaceOrderInput = Schemas['PlaceOrderCommand'];

/** POST ~/orders: crea el pedido en Placed; el token de acceso solo llega aquí. */
export const placeOrder = async (input: PlaceOrderInput) => {
  const { data } = await apiClient.post<Schemas['PlacedOrderDto']>('/orders', input);
  return data;
};

/** POST ~/orders/{código}/payments: crea el pago y devuelve adónde ir para pagar. */
export const startPayment = async (reservationCode: string, accessToken: string) => {
  const { data } = await apiClient.post<Schemas['PaymentRedirectDto']>(
    `/orders/${encodeURIComponent(reservationCode)}/payments`,
    undefined,
    { headers: { [ORDER_ACCESS_TOKEN_HEADER]: accessToken } },
  );
  return data;
};

/** Lleva el navegador a la pasarela: GET con la URL o POST con un formulario. */
export const goToGateway = (redirect: Schemas['PaymentRedirectDto']) => {
  if (redirect.method === 'GET') {
    window.location.assign(redirect.url);
    return;
  }
  const form = document.createElement('form');
  form.method = 'POST';
  form.action = redirect.url;
  Object.entries(redirect.formFields).forEach(([name, value]) => {
    const input = document.createElement('input');
    input.type = 'hidden';
    input.name = name;
    input.value = value;
    form.appendChild(input);
  });
  document.body.appendChild(form);
  form.submit();
};

/** Crear el pedido y empezar el pago, en un paso; deja el enlace de seguimiento guardado. */
export const usePayOrder = () =>
  useMutation({
    mutationFn: async (input: PlaceOrderInput) => {
      const placed = await placeOrder(input);
      const token = placed.accessToken || loadOrderAccess(placed.reservationCode) || '';
      saveOrderAccess(placed.reservationCode, token);
      const redirect = await startPayment(placed.reservationCode, token);
      return { placed, redirect };
    },
  });

export const useRetryPayment = () =>
  useMutation({
    mutationFn: ({
      reservationCode,
      accessToken,
    }: {
      reservationCode: string;
      accessToken: string;
    }) => startPayment(reservationCode, accessToken),
  });

const ACCESS_KEY = (reservationCode: string) => `comgas.order.${reservationCode}`;

/** El token del pedido en este navegador, por si la compra se repite y la API ya no lo devuelve. */
export const saveOrderAccess = (reservationCode: string, accessToken: string) => {
  try {
    if (accessToken) localStorage.setItem(ACCESS_KEY(reservationCode), accessToken);
  } catch {
    // Sin almacenamiento: el enlace sigue llegando por correo.
  }
};

export const loadOrderAccess = (reservationCode: string) => {
  try {
    return localStorage.getItem(ACCESS_KEY(reservationCode));
  } catch {
    return null;
  }
};

/** GET ~/orders/{código}: detalle para el pagador. */
export const useOrder = (reservationCode: string, accessToken: string) =>
  useQuery({
    queryKey: ['orders', reservationCode],
    queryFn: async () =>
      (
        await apiClient.get<Schemas['OrderDetailDto']>(`/orders/${encodeURIComponent(reservationCode)}`, {
          headers: { [ORDER_ACCESS_TOKEN_HEADER]: accessToken },
        })
      ).data,
    enabled: Boolean(reservationCode && accessToken),
  });

/** GET ~/orders/{código}/pickup-code: QR en SVG; solo si el pedido tiene código de recogida. */
export const usePickupCode = (reservationCode: string, accessToken: string, enabled: boolean) =>
  useQuery({
    queryKey: ['orders', reservationCode, 'pickup-code'],
    queryFn: async () =>
      (
        await apiClient.get<Schemas['PickupCodeDto']>(
          `/orders/${encodeURIComponent(reservationCode)}/pickup-code`,
          { headers: { [ORDER_ACCESS_TOKEN_HEADER]: accessToken } },
        )
      ).data,
    enabled,
  });

/** POST ~/orders/access-links: 204 siempre. */
export const useResendAccessLink = () =>
  useMutation({
    mutationFn: (input: Schemas['ResendOrderAccessLinkCommand']) =>
      apiClient.post('/orders/access-links', input),
  });

/** GET ~/orders/{código}/invoice: descarga el PDF de la factura (404 hasta que la DGII la acepta). */
export const useDownloadInvoice = () =>
  useMutation({
    mutationFn: async ({ reservationCode, accessToken }: { reservationCode: string; accessToken: string }) => {
      const response = await apiClient.get<Blob>(`/orders/${encodeURIComponent(reservationCode)}/invoice`, {
        headers: { [ORDER_ACCESS_TOKEN_HEADER]: accessToken },
        responseType: 'blob',
      });
      const url = URL.createObjectURL(response.data);
      const link = document.createElement('a');
      link.href = url;
      link.download = `${reservationCode}.pdf`;
      link.click();
      URL.revokeObjectURL(url);
    },
  });
