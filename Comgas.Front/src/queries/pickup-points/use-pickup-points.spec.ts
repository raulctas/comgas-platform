import { QueryClientProvider } from '@tanstack/react-query';
import { renderHook, waitFor } from '@testing-library/react';
import { createElement, type ReactNode } from 'react';

import { MUNICIPALITIES, PROVINCES } from 'data/coverage';
import { PRODUCTS } from 'data/products';
import { apiClient } from 'libs/api/api-client';
import { queryClient } from 'libs/query-client';
import { renderHookWithProviders } from 'test/test-utils';

import { toPickupPoint } from './pickup-points.transformer';
import { useAllPickupPoints, usePickupPoints } from './use-pickup-points';

const cienfuegos = PROVINCES.find(({ name }) => name === 'Cienfuegos')!;
const trinidad = MUNICIPALITIES.find(({ name }) => name === 'Trinidad')!;

describe('puntos de entrega', () => {
  it('toPickupPoint ordena el horario de lunes a domingo y une las coordenadas', () => {
    const point = toPickupPoint({
      pickupPointId: 'pp1',
      code: 'CFG-ABR',
      name: 'COMGAS Abreus',
      provinceName: 'Cienfuegos',
      municipalityName: 'Abreus',
      address: 'Calle 1',
      latitude: 22.2,
      longitude: -80.5,
      openingHours: [
        { weekDay: 'Friday', opensAt: '08:00', closesAt: '16:00' },
        { weekDay: 'Wednesday', opensAt: '08:00', closesAt: '16:00' },
      ],
      availableProductIds: [],
      soldOutProductIds: [],
      lastItems: [],
      backOnSaleDates: [],
      isProvisional: false,
    });

    expect(point.openingHours.map(({ weekDay }) => weekDay)).toEqual(['wednesday', 'friday']);
    expect(point.location).toEqual({ latitude: 22.2, longitude: -80.5 });
    expect(point.phone).toBeNull();
  });

  it('no pide nada sin provincia ni municipio', () => {
    const { result } = renderHookWithProviders(() => usePickupPoints({}));

    expect(result.current.fetchStatus).toBe('idle');
  });

  it('filtra por provincia', async () => {
    const { result } = renderHookWithProviders(() =>
      usePickupPoints({ provinceId: cienfuegos.provinceId }),
    );

    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data).toHaveLength(9);
    expect(result.current.data?.every(({ provinceName }) => provinceName === 'Cienfuegos')).toBe(
      true,
    );
  });

  it('filtra por municipio y servicio', async () => {
    const { result } = renderHookWithProviders(() =>
      usePickupPoints({
        municipalityId: trinidad.municipalityId,
        productId: PRODUCTS[1].productId,
      }),
    );

    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data?.map(({ code }) => code)).toEqual(['SSP-TRI']);
  });

  it('lo que queda no se guarda: al volver a comprar se pide otra vez', async () => {
    const get = vi.spyOn(apiClient, 'get');
    const wrapper = ({ children }: { children: ReactNode }) =>
      createElement(QueryClientProvider, { client: queryClient }, children);
    for (const calls of [1, 2]) {
      const { result, unmount } = renderHook(() => useAllPickupPoints(), { wrapper });
      expect(result.current.data).toBeUndefined();
      await waitFor(() => expect(result.current.isSuccess).toBe(true));
      expect(get).toHaveBeenCalledTimes(calls);
      unmount();
      await waitFor(() => expect(queryClient.getQueryCache().getAll()).toHaveLength(0));
    }
  });
});
