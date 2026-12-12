import { waitFor } from '@testing-library/react';

import { renderHookWithProviders } from 'test/test-utils';

import { usePurchaseOptions } from './use-purchase-options';

const optionsOf = async (contractNumber: string) => {
  const { result } = renderHookWithProviders(() => usePurchaseOptions(contractNumber));
  await waitFor(() => expect(result.current.isFetching).toBe(false));
  return result.current;
};

describe('usePurchaseOptions', () => {
  it('familia sin cilindros: dos cilindros nuevos, ninguna recarga', async () => {
    const { data } = await optionsOf('CG-2027-000101-4');

    expect(data).toMatchObject({ segment: 'family', heldCylinders: 0, municipalityName: 'Cruces' });
    expect(data?.options.map(({ type, maxQuantity }) => [type, maxQuantity])).toEqual([
      ['newCylinder', 2],
      ['refill', 0],
      ['installationModule', 10],
    ]);
  });

  it('familia con 2 cilindros: sin cilindros nuevos, 2 recargas y el último punto sugerido', async () => {
    const { data } = await optionsOf('CG-2027-000102-2');

    expect(data?.options.map(({ maxQuantity }) => maxQuantity)).toEqual([0, 2, 10]);
    expect(data?.suggestedPickupPointId).toBeTruthy();
  });

  it('negocio con 3 cilindros: hasta 7 nuevos', async () => {
    const { data } = await optionsOf('CG-2027-000103-0');

    expect(data?.segment).toBe('business');
    expect(data?.options[0].maxQuantity).toBe(7);
  });

  it('contrato inexistente: 404 ContractNotFound; suspendido: 409 ContractNotActive', async () => {
    expect((await optionsOf('CG-2027-999999-1')).error).toMatchObject({
      status: 404,
      code: 'ContractNotFound',
    });
    expect((await optionsOf('CG-2027-000104-9')).error).toMatchObject({
      status: 409,
      code: 'ContractNotActive',
    });
  });
});
