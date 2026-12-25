import { waitFor } from '@testing-library/react';

import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import { renderHookWithProviders } from 'test/test-utils';

import { usePurchaseOptions } from './use-purchase-options';

const optionsOf = async () => {
  const { result } = renderHookWithProviders(() => usePurchaseOptions(null));
  await waitFor(() => expect(result.current.isFetching).toBe(false));
  return result.current;
};

describe('usePurchaseOptions', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión: las de una primera compra', async () => {
    const { data } = await optionsOf();

    expect(data).toMatchObject({ heldCylinders: 0, suggestedContactId: null });
    expect(data?.options.map(({ maxQuantity }) => maxQuantity)).toEqual([2, 0, 10]);
  });

  it('con un cilindro: dos nuevos por pedido y una recarga, con lo de la última compra', async () => {
    signInMockCustomer();
    const { data } = await optionsOf();

    expect(data).toMatchObject({ heldCylinders: 1 });
    expect(data?.options.map(({ type, maxQuantity }) => [type, maxQuantity])).toEqual([
      ['newCylinder', 2],
      ['refill', 1],
      ['installationModule', 10],
    ]);
    expect(data?.suggestedPickupPointId).toBeTruthy();
    expect(data?.suggestedContactId).toBeTruthy();
  });
});
