import { z } from 'zod';

import { message } from './messages';
import { email, optionalText, requiredText } from './rules';

export const NATIONAL_ID_PATTERN = /^[0-9]{11}$/;
/** E.164: + y entre 7 y 15 dígitos. Los de Cuba (+53) tienen siempre 8 tras el prefijo. */
export const PHONE_PATTERN = /^\+(?:53[0-9]{8}|(?!53)[1-9][0-9]{6,14})$/;

export const BUSINESS_TYPES = [
  'Mipyme',
  'SelfEmployed',
  'Church',
  'Hostel',
  'Restaurant',
  'ForeignCompany',
  'Other',
] as const;

/** Un texto con formato: si falta, dice «obligatorio» y no «no válido». */
const matching = (pattern: RegExp, key: string, clean: (value: string) => string) =>
  z
    .string()
    .transform(clean)
    .pipe(z.string().min(1, message('required')).regex(pattern, message(key)));

/** Lo mismo, pero puede quedar vacío: pasa a null, como lo espera la API. */
const optionalMatching = (pattern: RegExp, key: string, clean: (value: string) => string) =>
  z
    .string()
    .transform(clean)
    .refine((value) => !value || pattern.test(value), message(key))
    .transform((value) => value || null);

const trimmed = (value: string) => value.trim();
/** Se aceptan espacios, guiones y paréntesis al escribir un teléfono. */
const compactPhone = (value: string) => value.replace(/[\s\-().]/g, '');

/** Teléfono que puede quedar vacío. */
export const optionalPhone = () => optionalMatching(PHONE_PATTERN, 'phone', compactPhone);

/** ContactForm: quién recoge en Cuba. */
export const contactSchema = z.object({
  fullName: requiredText(2, 120),
  nationalId: matching(NATIONAL_ID_PATTERN, 'nationalId', trimmed),
  phone: matching(PHONE_PATTERN, 'phone', compactPhone),
});
export type ContactFormValues = z.input<typeof contactSchema>;

/** BusinessInput: solo en la primera compra de un negocio. */
export const businessSchema = z.object({
  businessType: z
    .union([z.enum(BUSINESS_TYPES), z.literal('')])
    .refine((value) => value !== '', message('required')),
  businessName: requiredText(2, 150),
  taxId: requiredText(1, 20),
});
export type BusinessFormValues = z.input<typeof businessSchema>;

/** UpdateContractCommand: lo que se corrige desde el panel, con su nota. Un cliente puede no haber dado el domicilio. */
const correction = z.object({
  holderFullName: requiredText(2, 120),
  nationalId: optionalMatching(NATIONAL_ID_PATTERN, 'nationalId', trimmed),
  phone: optionalPhone(),
  email: email(),
  provinceId: z.string(),
  municipalityId: z.string().transform((value) => value || null),
  address: optionalText(250).refine(
    (value) => value === null || value.length >= 5,
    message('minLength', { count: 5 }),
  ),
  note: requiredText(1, 500),
});
/** La provincia solo sirve para elegir el municipio, y una familia no lleva datos de negocio. */
export const contractCorrectionSchema = (isBusiness: boolean) =>
  (isBusiness ? correction.merge(businessSchema) : correction).transform((values) => ({
    businessType: null,
    businessName: null,
    taxId: null,
    ...values,
    provinceId: undefined,
  }));
export type ContractCorrectionForm = z.input<typeof correction> & BusinessFormValues;
