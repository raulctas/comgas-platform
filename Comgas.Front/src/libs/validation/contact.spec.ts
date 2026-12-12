import { createTestI18n } from 'test/test-utils';

import { complaintSchema, contactMessageSchema } from './contact';
import { translateError } from './messages';

const { t } = createTestI18n('es');

const errorsOf = (result: {
  success: boolean;
  error?: { issues: { path: (string | number)[]; message: string }[] };
}) =>
  Object.fromEntries(
    (result.error?.issues ?? []).map(({ path, message }) => [
      path.join('.'),
      translateError(t, { message }),
    ]),
  );

describe('contactMessageSchema', () => {
  const valid = {
    name: 'Ana',
    email: 'ana@example.com',
    phone: '',
    message: 'Hola, tengo una duda.',
    website: '',
    acceptsPrivacy: true,
  };

  it('acepta un mensaje válido y deja en null los campos vacíos, como la API', () => {
    expect(contactMessageSchema.parse(valid)).toEqual({ ...valid, phone: null, website: null });
  });

  it('exige correo o teléfono', () => {
    expect(errorsOf(contactMessageSchema.safeParse({ ...valid, email: '' }))).toEqual({
      email: 'Escribe un correo o un teléfono para poder responderte.',
    });
    expect(
      contactMessageSchema.safeParse({ ...valid, email: '', phone: '+53 5 123 4567' }).success,
    ).toBe(true);
  });

  it('valida longitudes, formato de correo, privacidad y el campo trampa', () => {
    const errors = errorsOf(
      contactMessageSchema.safeParse({
        name: 'A',
        email: 'no-es-correo',
        phone: '',
        message: 'corto',
        website: 'spam',
        acceptsPrivacy: false,
      }),
    );
    expect(errors).toMatchObject({
      name: 'Escribe al menos 2 caracteres.',
      email: 'Escribe un correo válido, por ejemplo nombre@correo.com.',
      message: 'Escribe al menos 10 caracteres.',
      acceptsPrivacy: 'Tienes que aceptar la política de privacidad.',
    });
    expect(errors).toHaveProperty('website');
  });
});

describe('complaintSchema', () => {
  const valid = {
    type: 'Complaint' as const,
    contractNumber: 'cg-2027-000123-7',
    reservationCode: '',
    senderName: 'Ana Pérez',
    senderEmail: 'ana@example.com',
    message: 'El punto estaba cerrado en su horario.',
    acceptsPrivacy: true,
  };

  it('pasa el contrato a mayúsculas y deja el código de reserva en null', () => {
    expect(complaintSchema.parse(valid)).toMatchObject({
      contractNumber: 'CG-2027-000123-7',
      reservationCode: null,
    });
  });

  it('valida el formato del número de contrato y del código de reserva', () => {
    expect(
      errorsOf(
        complaintSchema.safeParse({ ...valid, contractNumber: '123', reservationCode: 'ABC' }),
      ),
    ).toEqual({
      contractNumber: 'El número de contrato tiene este formato: CG-2027-000123-7.',
      reservationCode: 'El código de reserva tiene 10 letras y números.',
    });
    expect(complaintSchema.safeParse({ ...valid, reservationCode: 'abcd23efgh' }).success).toBe(
      true,
    );
  });

  it('el correo es obligatorio', () => {
    expect(errorsOf(complaintSchema.safeParse({ ...valid, senderEmail: '' }))).toEqual({
      senderEmail: 'Este campo es obligatorio.',
    });
  });
});
