import type { Schemas } from 'libs/api/schemas';

/**
 * Catálogo de la fase 1 (Datos iniciales y protección de datos). Los nombres y
 * descripciones están en los ficheros de traducción, por slug (`products.<slug>`).
 */
export const PRODUCTS: Schemas['ProductDto'][] = [
  {
    productId: '0193e2c0-0002-7000-8000-000000000001',
    slug: 'cilindro-nuevo-10kg',
    type: 'NewCylinderWithGas',
    weightKilograms: 10,
    price: { amount: 105, currencyId: 'USD' },
  },
  {
    productId: '0193e2c0-0002-7000-8000-000000000002',
    slug: 'recarga-10kg',
    type: 'Refill',
    weightKilograms: 10,
    price: { amount: 39, currencyId: 'USD' },
  },
  {
    productId: '0193e2c0-0002-7000-8000-000000000003',
    slug: 'modulo-instalacion',
    type: 'InstallationModule',
    weightKilograms: null,
    price: { amount: 20, currencyId: 'USD' },
  },
];
