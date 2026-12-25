import { createTestI18n } from 'test/test-utils';

import {
  businessSchema,
  type ContactFormValues,
  contactSchema,
  contractCorrectionSchema,
} from './contract';
import { translateError } from './messages';

const { t } = createTestI18n('es');

const errorsOf = (result: {
  error?: { issues: { path: (string | number)[]; message: string }[] };
}) =>
  (result.error?.issues ?? []).reduce<Record<string, string | undefined>>(
    (errors, { path, message }) => {
      const field = path.join('.');
      return field in errors ? errors : { ...errors, [field]: translateError(t, { message }) };
    },
    {},
  );

const contact: ContactFormValues = {
  fullName: 'María Pérez García',
  nationalId: ' 85010112345 ',
  phone: '+53 5 123-4567',
};

describe('contactSchema', () => {
  it('limpia el carné y deja el teléfono en E.164', () => {
    expect(contactSchema.parse(contact)).toEqual({
      fullName: 'María Pérez García',
      nationalId: '85010112345',
      phone: '+5351234567',
    });
  });

  it('el carné tiene 11 dígitos y el teléfono lleva prefijo de país', () => {
    expect(
      errorsOf(
        contactSchema.safeParse({ ...contact, nationalId: '8501011234A', phone: '51234567' }),
      ),
    ).toEqual({
      nationalId: 'El carné de identidad tiene 11 dígitos, sin espacios ni letras.',
      phone:
        'Revisa el teléfono: faltan o sobran cifras. En Cuba son 8 dígitos, por ejemplo 5 123 4567.',
    });
  });

  it.each([
    ['+53 5 123 4567', true],
    ['+53 5 123 456', false],
    ['+53 5 123 45678', false],
    ['+34 600 000 000', true],
  ])('teléfono %s: %s', (phone, isValid) => {
    expect(contactSchema.safeParse({ ...contact, phone }).success).toBe(isValid);
  });

  it('todo es obligatorio', () => {
    expect(errorsOf(contactSchema.safeParse({ fullName: '', nationalId: ' ', phone: '' }))).toEqual(
      {
        fullName: 'Este campo es obligatorio.',
        nationalId: 'Este campo es obligatorio.',
        phone: 'Este campo es obligatorio.',
      },
    );
  });
});

describe('businessSchema', () => {
  it('un negocio necesita tipo, nombre y NIT', () => {
    expect(
      errorsOf(businessSchema.safeParse({ businessType: '', businessName: '', taxId: '' })),
    ).toEqual({
      businessType: 'Este campo es obligatorio.',
      businessName: 'Este campo es obligatorio.',
      taxId: 'Este campo es obligatorio.',
    });
  });
});

describe('contractCorrectionSchema', () => {
  const values = {
    holderFullName: 'María Pérez García',
    nationalId: '',
    phone: '',
    email: 'maria@example.com',
    provinceId: '',
    municipalityId: '',
    address: '',
    note: 'Correo corregido',
    businessType: '',
    businessName: '',
    taxId: '',
  };

  it('una familia puede no tener carné, teléfono ni domicilio: van a null', () => {
    expect(contractCorrectionSchema(false).parse(values)).toEqual({
      businessType: null,
      businessName: null,
      taxId: null,
      holderFullName: 'María Pérez García',
      nationalId: null,
      phone: null,
      email: 'maria@example.com',
      municipalityId: null,
      address: null,
      note: 'Correo corregido',
    });
  });

  it('lo que se escriba tiene que valer, y la nota es obligatoria', () => {
    expect(
      Object.keys(
        errorsOf(
          contractCorrectionSchema(false).safeParse({
            ...values,
            nationalId: '123',
            phone: '5',
            address: 'C/1',
            note: '',
          }),
        ),
      ).sort(),
    ).toEqual(['address', 'nationalId', 'note', 'phone']);
  });

  it('un negocio conserva los suyos', () => {
    expect(
      contractCorrectionSchema(true).parse({
        ...values,
        businessType: 'Hostel',
        businessName: 'Hostal La Ceiba',
        taxId: '01234567890',
      }),
    ).toMatchObject({ businessType: 'Hostel', businessName: 'Hostal La Ceiba' });
  });
});
