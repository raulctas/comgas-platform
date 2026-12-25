import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';

import { type ContactFormValues, contactSchema } from 'libs/validation';
import { type Contact, useSaveContact } from 'queries/contacts';

/** El formulario de una persona que recoge: nueva o, con `contact`, para corregirla. */
export const useContactForm = (contact?: Contact, defaults?: Partial<ContactFormValues>) => {
  const save = useSaveContact(contact?.contactId);
  const form = useForm<ContactFormValues>({
    resolver: zodResolver(contactSchema),
    defaultValues: {
      fullName: contact?.fullName ?? defaults?.fullName ?? '',
      nationalId: contact?.nationalId ?? '',
      phone: contact?.phone ?? defaults?.phone ?? '',
    },
  });
  /** Valida y guarda; si algo falla, se queda en el formulario y lo dice. */
  const submit = (onSaved: (saved: Contact) => void) =>
    form.handleSubmit(async (values) => {
      try {
        onSaved(await save.mutateAsync(values));
      } catch {
        // El aviso sale del estado de la mutación.
      }
    })();

  return { form, submit, isSaving: save.isPending, error: save.error };
};
