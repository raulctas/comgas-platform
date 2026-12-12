import { createTestI18n } from 'test/test-utils';

import { contractSchema, ContractForm } from './contract';
import { translateError } from './messages';

const { t } = createTestI18n('es');

const errorsOf = (values: ContractForm) => {
  const result = contractSchema.safeParse(values);
  return (result.error?.issues ?? []).reduce<Record<string, string | undefined>>(
    (errors, { path, message }) => {
      const field = path.join('.');
      return field in errors ? errors : { ...errors, [field]: translateError(t, { message }) };
    },
    {},
  );
};

const family: ContractForm = {
  segment: 'Family',
  businessType: '',
  businessName: '',
  taxId: '',
  holderFullName: 'María Pérez García',
  nationalId: '85010112345',
  phone: '+53 5 123-4567',
  email: 'maria@example.com',
  provinceId: 'p1',
  municipalityId: 'm1',
  address: 'Calle 37 nº 5402',
  website: '',
  acceptsTerms: true,
  acceptsPrivacy: true,
};

describe('contractSchema', () => {
  it('una familia válida da el comando de la API: teléfono E.164, sin provincia y sin datos de negocio', () => {
    expect(contractSchema.parse(family)).toEqual({
      segment: 'Family',
      businessType: null,
      businessName: null,
      taxId: null,
      holderFullName: 'María Pérez García',
      nationalId: '85010112345',
      phone: '+5351234567',
      email: 'maria@example.com',
      municipalityId: 'm1',
      address: 'Calle 37 nº 5402',
      website: null,
      acceptsTerms: true,
      acceptsPrivacy: true,
    });
  });

  it('el carné tiene 11 dígitos y el teléfono lleva prefijo de país', () => {
    expect(errorsOf({ ...family, nationalId: '8501011234', phone: '51234567' })).toEqual({
      nationalId: 'El carné de identidad tiene 11 dígitos, sin espacios ni letras.',
      phone: 'Escribe el teléfono con el prefijo del país, por ejemplo +53 5 123 4567.',
    });
    expect(errorsOf({ ...family, nationalId: '8501011234A' })).toHaveProperty('nationalId');
  });

  it('exige municipio, dirección y las dos aceptaciones', () => {
    expect(
      errorsOf({
        ...family,
        municipalityId: '',
        address: 'C/1',
        acceptsTerms: false,
        acceptsPrivacy: false,
      }),
    ).toEqual({
      municipalityId: 'Elige el municipio de tu domicilio.',
      address: 'Escribe al menos 5 caracteres.',
      acceptsTerms: 'Tienes que aceptar las condiciones del contrato de servicio.',
      acceptsPrivacy: 'Tienes que aceptar la política de privacidad.',
    });
  });

  it('un negocio necesita tipo, nombre y NIT', () => {
    expect(errorsOf({ ...family, segment: 'Business' })).toEqual({
      businessType: 'Este campo es obligatorio.',
      businessName: 'Este campo es obligatorio.',
      taxId: 'Este campo es obligatorio.',
    });
    expect(
      contractSchema.parse({
        ...family,
        segment: 'Business',
        businessType: 'Hostel',
        businessName: 'Hostal La Ceiba',
        taxId: '01234567890',
      }),
    ).toMatchObject({
      businessType: 'Hostel',
      businessName: 'Hostal La Ceiba',
      taxId: '01234567890',
    });
  });
});
