import type { Schemas } from 'libs/api/schemas';

/** Catálogo de la fase 1 (Datos iniciales y protección de datos), para el modo simulado. */
export const PRODUCTS: Schemas['ProductDto'][] = [
  {
    productId: '0193e2c0-0002-7000-8000-000000000001',
    slug: 'cilindro-nuevo-10kg',
    name: { es: 'Cilindro nuevo con gas', en: 'New cylinder with gas' },
    description: {
      es: 'Un cilindro nuevo con 10 kg de gas licuado. El cilindro pasa a ser tuyo.',
      en: 'A new cylinder with 10 kg of LPG. The cylinder becomes yours.',
    },
    type: 'NewCylinderWithGas',
    weightKilograms: 10,
    price: { amount: 105, currencyId: 'USD' },
  },
  {
    productId: '0193e2c0-0002-7000-8000-000000000002',
    slug: 'recarga-10kg',
    name: { es: 'Recarga de 10 kg', en: '10 kg refill' },
    description: {
      es: 'Entregas tu cilindro vacío y te llevas uno lleno. Solo pagas el gas.',
      en: 'Hand in your empty cylinder and take a full one. You only pay for the gas.',
    },
    type: 'Refill',
    weightKilograms: 10,
    price: { amount: 39, currencyId: 'USD' },
  },
  {
    productId: '0193e2c0-0002-7000-8000-000000000003',
    slug: 'modulo-instalacion',
    name: { es: 'Módulo de instalación', en: 'Installation kit' },
    description: {
      es: 'El módulo para conectar el cilindro a tu cocina con seguridad.',
      en: 'The kit to connect the cylinder to your stove safely.',
    },
    type: 'InstallationModule',
    weightKilograms: null,
    price: { amount: 20, currencyId: 'USD' },
  },
];
