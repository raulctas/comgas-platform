import { MUNICIPALITIES, PROVINCES } from './coverage';
import { PICKUP_POINTS } from './pickup-points';
import { PRODUCTS } from './products';

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;

describe('datos simulados', () => {
  it('todos los ids son UUID y no se repiten', () => {
    const ids = [
      ...PRODUCTS.map(({ productId }) => productId),
      ...PROVINCES.map(({ provinceId }) => provinceId),
      ...MUNICIPALITIES.map(({ municipalityId }) => municipalityId),
      ...PICKUP_POINTS.map(({ pickupPointId }) => pickupPointId),
    ];
    expect(ids.every((id) => UUID.test(id))).toBe(true);
    expect(new Set(ids).size).toBe(ids.length);
  });

  it('cada punto está en un municipio con cobertura y ofrece servicios que existen', () => {
    const productIds = new Set(PRODUCTS.map(({ productId }) => productId));
    PICKUP_POINTS.forEach((point) => {
      const municipality = MUNICIPALITIES.find(
        ({ municipalityId }) => municipalityId === point.municipalityId,
      );
      expect(municipality?.hasCoverage, point.code).toBe(true);
      expect(municipality?.provinceId).toBe(point.provinceId);
      expect(point.availableProductIds.every((id) => productIds.has(id))).toBe(true);
      expect(point.openingHours.length).toBeGreaterThan(0);
    });
  });

  it('los precios son los acordados con el cliente', () => {
    expect(
      PRODUCTS.map(({ slug, price }) => `${slug}=${price.amount} ${price.currencyId}`),
    ).toEqual(['cilindro-nuevo-10kg=105 USD', 'recarga-10kg=39 USD', 'modulo-instalacion=20 USD']);
  });
});
