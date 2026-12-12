import { z } from 'zod';

import { message } from './messages';

/**
 * Reglas de formato de los contratos de la API (docs/openapi.yaml). Repetirlas en la
 * web evita idas y vueltas; la API vuelve a validar y manda sobre estas.
 */
export const CONTRACT_NUMBER_PATTERN = /^CG-[0-9]{4}-[0-9]{6}-[0-9]$/;
export const RESERVATION_CODE_PATTERN = /^[A-HJ-NP-Z2-9]{10}$/;

/** Texto obligatorio, sin espacios a los lados, con longitud mínima y máxima. */
export const requiredText = (min: number, max: number) =>
  z
    .string()
    .trim()
    .min(1, message('required'))
    .min(min, message('minLength', { count: min }))
    .max(max, message('maxLength', { count: max }));

/** Texto opcional: vacío pasa a null, como lo espera la API. */
export const optionalText = (max: number) =>
  z
    .string()
    .trim()
    .max(max, message('maxLength', { count: max }))
    .transform((value) => value || null);

/** Correo obligatorio: si está vacío dice "obligatorio", no "correo no válido". */
export const email = () =>
  z
    .string()
    .trim()
    .superRefine((value, context) => {
      const problem = !value
        ? message('required')
        : !z.string().email().safeParse(value).success
          ? message('email')
          : value.length > 254
            ? message('maxLength', { count: 254 })
            : null;
      if (problem) {
        context.addIssue({ code: z.ZodIssueCode.custom, message: problem });
      }
    });

export const contractNumber = () =>
  z
    .string()
    .trim()
    .toUpperCase()
    .min(1, message('required'))
    .regex(CONTRACT_NUMBER_PATTERN, message('contractNumber'));

export const optionalReservationCode = () =>
  z
    .string()
    .trim()
    .toUpperCase()
    .refine(
      (value) => value === '' || RESERVATION_CODE_PATTERN.test(value),
      message('reservationCode'),
    )
    .transform((value) => value || null);

/** Casilla que hay que marcar (const: true en la API). */
export const mustAccept = (key: string) => z.boolean().refine((value) => value, message(key));
