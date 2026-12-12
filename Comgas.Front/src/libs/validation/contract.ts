import { z } from 'zod';

import { message } from './messages';
import { email, mustAccept, requiredText } from './rules';

export const NATIONAL_ID_PATTERN = /^[0-9]{11}$/;
/** E.164: + y entre 7 y 15 dígitos. */
export const PHONE_PATTERN = /^\+[1-9][0-9]{6,14}$/;

export const BUSINESS_TYPES = [
  'Mipyme',
  'SelfEmployed',
  'Church',
  'Hostel',
  'Restaurant',
  'ForeignCompany',
  'Other',
] as const;

/** Teléfono con prefijo de país; se aceptan espacios, guiones y paréntesis al escribirlo. */
const phone = () =>
  z
    .string()
    .transform((value) => value.replace(/[\s\-().]/g, ''))
    .superRefine((value, context) => {
      const problem = !value
        ? message('required')
        : !PHONE_PATTERN.test(value)
          ? message('phone')
          : null;
      if (problem) {
        context.addIssue({ code: z.ZodIssueCode.custom, message: problem });
      }
    });

/** CreateContractCommand (ContractData + aceptaciones). */
export const contractSchema = z
  .object({
    segment: z.enum(['Family', 'Business']),
    businessType: z.union([z.enum(BUSINESS_TYPES), z.literal('')]),
    businessName: z.string().trim(),
    taxId: z.string().trim(),
    holderFullName: requiredText(2, 120),
    nationalId: z
      .string()
      .trim()
      .superRefine((value, context) => {
        const problem = !value
          ? message('required')
          : !NATIONAL_ID_PATTERN.test(value)
            ? message('nationalId')
            : null;
        if (problem) {
          context.addIssue({ code: z.ZodIssueCode.custom, message: problem });
        }
      }),
    phone: phone(),
    email: email(),
    provinceId: z.string(),
    municipalityId: z.string().min(1, message('municipality')),
    address: requiredText(5, 250),
    website: z
      .string()
      .max(0)
      .transform(() => null),
    acceptsTerms: mustAccept('acceptTerms'),
    acceptsPrivacy: mustAccept('acceptPrivacy'),
  })
  .superRefine((values, context) => {
    if (values.segment !== 'Business') {
      return;
    }
    const require = (
      path: 'businessType' | 'businessName' | 'taxId',
      ok: boolean,
      key: string,
      extra?: Record<string, unknown>,
    ) => {
      if (!ok) {
        context.addIssue({
          code: z.ZodIssueCode.custom,
          path: [path],
          message: message(key, extra),
        });
      }
    };
    require('businessType', values.businessType !== '', 'required');
    require('businessName', values.businessName.length > 0, 'required');
    require('businessName', values.businessName.length === 0 ||
      values.businessName.length >= 2, 'minLength', { count: 2 });
    require('businessName', values.businessName.length <= 150, 'maxLength', { count: 150 });
    require('taxId', values.taxId.length > 0, 'required');
    require('taxId', values.taxId.length <= 20, 'maxLength', { count: 20 });
  })
  // La provincia solo sirve para elegir el municipio: no va a la API.
  .transform((values) => {
    const isBusiness = values.segment === 'Business';
    return {
      segment: values.segment,
      businessType: isBusiness && values.businessType ? values.businessType : null,
      businessName: isBusiness ? values.businessName : null,
      taxId: isBusiness ? values.taxId : null,
      holderFullName: values.holderFullName,
      nationalId: values.nationalId,
      phone: values.phone,
      email: values.email,
      municipalityId: values.municipalityId,
      address: values.address,
      website: values.website,
      acceptsTerms: values.acceptsTerms,
      acceptsPrivacy: values.acceptsPrivacy,
    };
  });

export type ContractForm = z.input<typeof contractSchema>;
/** Lo que irá a POST ~/contracts, salvo languageCode e idempotencyKey, que pone la página. */
export type ContractCommand = z.output<typeof contractSchema>;
