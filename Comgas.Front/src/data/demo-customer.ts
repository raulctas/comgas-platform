import type { Schemas } from 'libs/api/schemas';
import type { CurrentUser } from 'queries/accounts';

/**
 * Cliente de ejemplo del modo simulado, el mismo que carga la API en local
 * (DevelopmentCustomer), con el correo confirmado, un contrato y un cilindro.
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

export const DEMO_CONTRACT_NUMBER = 'CG-2027-000102-5';
export const DEMO_HELD_CYLINDERS = 1;

/** Quién puede recoger sus pedidos. */
export const DEMO_CONTACTS: Schemas['ContactDto'][] = [
  {
    contactId: '0197a000-0000-7000-8000-000000000011',
    fullName: 'María Pérez García',
    nationalId: '85010112345',
    phone: '+5350000101',
  },
  {
    contactId: '0197a000-0000-7000-8000-000000000012',
    fullName: 'Yamila Rodríguez López',
    nationalId: '90020223456',
    phone: '+5350000102',
  },
];
