import { waitFor } from '@testing-library/react';

import { apiClient } from 'libs/api/api-client';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import { renderHookWithProviders } from 'test/test-utils';

import { usePurchaseOptions } from './use-purchase-options';

const optionsOf = async (isBusiness: boolean) => {
  const { result } = renderHookWithProviders(() => usePurchaseOptions(isBusiness, null));
  await waitFor(() => expect(result.current.isFetching).toBe(false));
  return result.current;
};

describe('usePurchaseOptions', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión: las de una primera compra', async () => {
    const { data } = await optionsOf(false);

    expect(data).toMatchObject({ hasBought: false, heldCylinders: 0, suggestedContactId: null });
    expect(data?.options.map(({ maxQuantity }) => maxQuantity)).toEqual([2, 0, 10]);
  });

  it('con un cilindro: otro nuevo y una recarga, con lo de la última compra', async () => {
    signInMockCustomer();
    const { data } = await optionsOf(false);

    expect(data).toMatchObject({ hasBought: true, heldCylinders: 1 });
    expect(data?.options.map(({ type, maxQuantity }) => [type, maxQuantity])).toEqual([
      ['newCylinder', 1],
      ['refill', 1],
      ['installationModule', 10],
    ]);
    expect(data?.suggestedPickupPointId).toBeTruthy();
    expect(data?.suggestedContactId).toBeTruthy();
  });

  it('dice si es para un negocio', async () => {
    signInMockCustomer();
    const get = vi.spyOn(apiClient, 'get');
    await optionsOf(true);

    expect(get).toHaveBeenCalledWith('/purchase-options', {
      params: { isBusiness: true },
    });
  });
});
