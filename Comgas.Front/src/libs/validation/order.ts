import { z } from 'zod';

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
