import { waitFor } from '@testing-library/react';

import { renderHookWithProviders } from 'test/test-utils';

import { toProduct } from './catalog.transformer';
import { useProduct, useProducts } from './use-products';

describe('catálogo', () => {
  it('toProduct pasa del DTO al tipo de la web', () => {
    expect(
      toProduct({
        productId: 'p1',
        slug: 'recarga-10kg',
        name: { es: 'Recarga', en: 'Refill' },
        description: { es: 'Gas', en: 'Gas' },
        type: 'Refill',
        weightKilograms: 10,
        price: { amount: 39, currencyId: 'USD' },
      }),
    ).toEqual({
      id: 'p1',
      slug: 'recarga-10kg',
      name: { es: 'Recarga', en: 'Refill' },
      description: { es: 'Gas', en: 'Gas' },
      type: 'refill',
      weightKilograms: 10,
      price: { amount: 39, currency: 'USD' },
    });
  });

  it('useProducts devuelve los tres servicios con su precio', async () => {
    const { result } = renderHookWithProviders(() => useProducts());

    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data?.map(({ slug, price }) => [slug, price.amount])).toEqual([
      ['cilindro-nuevo-10kg', 105],
      ['recarga-10kg', 39],
      ['modulo-instalacion', 20],
    ]);
    expect(result.current.data?.[2].weightKilograms).toBeNull();
  });

  it('useProduct no pide nada sin slug y da error con uno que no existe', async () => {
    const empty = renderHookWithProviders(() => useProduct(undefined));
    expect(empty.result.current.fetchStatus).toBe('idle');

    const missing = renderHookWithProviders(() => useProduct('no-existe'));
    await waitFor(() => expect(missing.result.current.isError).toBe(true));
    expect(missing.result.current.error).toMatchObject({ status: 404 });
  });
});
