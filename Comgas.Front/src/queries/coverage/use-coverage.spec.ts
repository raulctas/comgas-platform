import { waitFor } from '@testing-library/react';

import { renderHookWithProviders } from 'test/test-utils';

import { useMunicipalities, useProvinces } from './use-coverage';

describe('cobertura', () => {
  it('useProvinces devuelve las 16 provincias ordenadas, con su cobertura', async () => {
    const { result } = renderHookWithProviders(() => useProvinces());

    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    const provinces = result.current.data!;
    expect(provinces).toHaveLength(16);
    expect(provinces[0].name).toBe('Artemisa');
    expect(provinces.filter(({ hasCoverage }) => hasCoverage).map(({ name }) => name)).toEqual([
      'Cienfuegos',
      'La Habana',
      'Sancti Spíritus',
    ]);
  });

  it('useMunicipalities espera a tener provincia y luego trae sus municipios', async () => {
    const { result: provinces } = renderHookWithProviders(() => useProvinces());
    await waitFor(() => expect(provinces.current.isSuccess).toBe(true));
    const cienfuegos = provinces.current.data!.find(({ name }) => name === 'Cienfuegos')!;

    const idle = renderHookWithProviders(() => useMunicipalities(undefined));
    expect(idle.result.current.fetchStatus).toBe('idle');

    const { result } = renderHookWithProviders(() => useMunicipalities(cienfuegos.id));
    await waitFor(() => expect(result.current.isSuccess).toBe(true));
    expect(result.current.data).toHaveLength(8);
    expect(
      result.current.data?.map(({ name, pickupPointsQuantity }) => `${name}: ${pickupPointsQuantity}`),
    ).toContain('Cruces: 2');
  });
});
