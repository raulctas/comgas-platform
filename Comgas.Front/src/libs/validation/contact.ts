import { z } from 'zod';

import { optionalPhone } from './contract';
import { message } from './messages';
import { contractNumber, email, mustAccept, optionalReservationCode, requiredText } from './rules';

/** SubmitContactMessageCommand: email o teléfono obligatorio. */
export const contactMessageSchema = z
  .object({
    name: requiredText(2, 120),
    email: z
      .string()
      .trim()
      .refine(
        (value) => value === '' || z.string().email().safeParse(value).success,
        message('email'),
      )
      .transform((value) => value || null),
    phone: optionalPhone(),
    message: requiredText(10, 4000),
    /** Campo trampa: lo rellenan los robots, nunca una persona. */
    website: z
      .string()
      .max(0)
      .transform(() => null),
    acceptsPrivacy: mustAccept('acceptPrivacy'),
  })
  .superRefine((values, context) => {
    if (!values.email && !values.phone) {
      context.addIssue({
        code: z.ZodIssueCode.custom,
        path: ['email'],
        message: message('emailOrPhone'),
      });
    }
  });

export type ContactMessageForm = z.input<typeof contactMessageSchema>;
export type ContactMessageCommand = z.output<typeof contactMessageSchema>;

/** SubmitComplaintCommand. */
export const complaintSchema = z.object({
  type: z.enum(['Complaint', 'Suggestion']),
  contractNumber: contractNumber(),
  reservationCode: optionalReservationCode(),
  senderName: requiredText(2, 120),
  senderEmail: email(),
  message: requiredText(10, 4000),
  acceptsPrivacy: mustAccept('acceptPrivacy'),
});

export type ComplaintForm = z.input<typeof complaintSchema>;
export type ComplaintCommand = z.output<typeof complaintSchema>;
