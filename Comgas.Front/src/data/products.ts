import type { Schemas } from 'libs/api/schemas';

/**
 * Catálogo de la fase 1 (Datos iniciales y protección de datos). Los nombres y
 * descripciones están en los ficheros de traducción, por slug (`products.<slug>`).
 */
export const PRODUCTS: Schemas['ProductDto'][] = [
  {
    productId: 'e0f33f5b-dc92-52ec-9585-b19ff5b5a6c1',
    slug: 'cilindro-nuevo-10kg',
    type: 'NewCylinderWithGas',
    weightKilograms: 10,
    price: { amount: 105, currencyId: 'USD' },
  },
  {
    productId: '8bf74349-28a5-5fbe-b4f0-88fbde5fd54d',
    slug: 'recarga-10kg',
    type: 'Refill',
    weightKilograms: 10,
    price: { amount: 39, currencyId: 'USD' },
  },
  {
    productId: '682f7140-414d-5561-880e-c7ad5276122f',
    slug: 'modulo-instalacion',
    type: 'InstallationModule',
    weightKilograms: null,
    price: { amount: 20, currencyId: 'USD' },
  },
];
