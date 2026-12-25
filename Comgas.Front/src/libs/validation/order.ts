import { z } from 'zod';

import { optionalPhone } from './contract';
import { message } from './messages';
import { email, mustAccept, requiredText } from './rules';

/** PayerInput + aceptación de las condiciones de venta (PlaceOrderCommand.acceptsTerms). */
export const payerSchema = z.object({
  fullName: requiredText(2, 120),
  email: email(),
  phone: optionalPhone(),
  countryId: z.string().regex(/^[A-Z]{2}$/, message('country')),
  acceptsTerms: mustAccept('acceptTerms'),
});

export type PayerForm = z.input<typeof payerSchema>;
export type PayerInput = z.output<typeof payerSchema>;
