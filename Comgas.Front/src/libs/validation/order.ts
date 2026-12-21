import { z } from 'zod';

import { NATIONAL_ID_PATTERN } from './contract';
import { message } from './messages';
import { contractNumber, email, mustAccept, optionalText, requiredText } from './rules';

/** Paso 1 de la compra. */
export const contractNumberSchema = z.object({ contractNumber: contractNumber() });
export type ContractNumberForm = z.input<typeof contractNumberSchema>;

/** PayerInput + aceptación de las condiciones de venta (PlaceOrderCommand.acceptsTerms). */
export const payerSchema = z.object({
  fullName: requiredText(2, 120),
  email: email(),
  phone: optionalText(30),
  countryId: z.string().regex(/^[A-Z]{2}$/, message('country')),
  acceptsTerms: mustAccept('acceptSaleTerms'),
});

export type PayerForm = z.input<typeof payerSchema>;
export type PayerInput = z.output<typeof payerSchema>;

/** Quién recoge (PlaceOrderCommand.pickup): el titular, o la persona que se autorice. */
export const pickupSchema = z
  .object({
    pickupMode: z.enum(['holder', 'other']),
    pickupFullName: z.string().trim(),
    pickupNationalId: z.string().trim(),
  })
  .superRefine((values, context) => {
    if (values.pickupMode === 'holder') {
      return;
    }
    if (values.pickupFullName.length < 2) {
      context.addIssue({
        code: z.ZodIssueCode.custom,
        message: message('required'),
        path: ['pickupFullName'],
      });
    }
    if (!NATIONAL_ID_PATTERN.test(values.pickupNationalId)) {
      context.addIssue({
        code: z.ZodIssueCode.custom,
        message: message(values.pickupNationalId ? 'nationalId' : 'required'),
        path: ['pickupNationalId'],
      });
    }
  });

/** Paso 4 completo: quién paga, quién recoge y las condiciones de venta. */
export const purchaseSchema = payerSchema.and(pickupSchema);
export type PurchaseForm = z.input<typeof purchaseSchema>;
