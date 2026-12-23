import type { AccountContract } from 'queries/account-contracts';
import type { CurrentUser } from 'queries/accounts';

/**
 * Cliente de ejemplo del modo simulado, el mismo que carga la API en local
 * (DevelopmentCustomer): dueño de los contratos de ejemplo, con el correo confirmado.
 */
export const DEMO_CUSTOMER_EMAIL = 'cliente@example.com';
export const DEMO_CUSTOMER_PASSWORD = 'Comgas-demo-2027';

export const DEMO_CUSTOMER: CurrentUser = {
  userId: '0197a000-0000-7000-8000-000000000001',
  email: DEMO_CUSTOMER_EMAIL,
  fullName: 'Lucía Rodríguez',
  role: 'Customer',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
  isEmailConfirmed: true,
  phone: '+34 600 000 000',
  countryId: 'ES',
};

/** Los contratos de ejemplo, tal como los devuelve GET ~/accounts/me/contracts. */
export const DEMO_CUSTOMER_CONTRACTS: AccountContract[] = [
  {
    contractNumber: 'CG-2027-000101-7',
    segment: 'Family',
    businessName: null,
    holderFullName: 'María Pérez García',
    municipalityName: 'Cruces',
    provinceName: 'Cienfuegos',
    status: 'Active',
    heldCylindersQuantity: 0,
    createdAt: '2026-12-01T10:00:00Z',
  },
  {
    contractNumber: 'CG-2027-000102-5',
    segment: 'Family',
    businessName: null,
    holderFullName: 'Yamila Rodríguez López',
    municipalityName: 'Abreus',
    provinceName: 'Cienfuegos',
    status: 'Active',
    heldCylindersQuantity: 2,
    createdAt: '2026-12-02T10:00:00Z',
  },
  {
    contractNumber: 'CG-2027-000103-3',
    segment: 'Business',
    businessName: 'Hostal La Ceiba',
    holderFullName: 'Alberto Díaz Martínez',
    municipalityName: 'Boyeros',
    provinceName: 'La Habana',
    status: 'Active',
    heldCylindersQuantity: 3,
    createdAt: '2026-12-03T10:00:00Z',
  },
  {
    contractNumber: 'CG-2027-000104-1',
    segment: 'Family',
    businessName: null,
    holderFullName: 'Rosa Gómez Pérez',
    municipalityName: 'Trinidad',
    provinceName: 'Sancti Spíritus',
    status: 'Suspended',
    heldCylindersQuantity: 1,
    createdAt: '2026-12-04T10:00:00Z',
  },
];
