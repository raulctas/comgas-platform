import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/** Una persona de Cuba que puede recoger los pedidos del cliente. */
export type Contact = Schemas['ContactDto'];

const URL = '/accounts/me/contacts';

/** GET ~/accounts/me/contacts: por nombre. */
export const useContacts = (enabled = true) =>
  useQuery({
    queryKey: queryKeys.contacts.all,
    queryFn: async () => (await apiClient.get<Contact[]>(URL)).data,
    enabled,
  });

/** POST o, con su id, PUT. 409 si ese carné ya está en la lista. Termina cuando la lista ya lo trae. */
export const useSaveContact = (contactId?: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (input: Schemas['ContactForm']) =>
      (contactId
        ? await apiClient.put<Contact>(`${URL}/${contactId}`, input)
        : await apiClient.post<Contact>(URL, input)
      ).data,
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.contacts.all }),
  });
};

/** DELETE ~/accounts/me/contacts/{id}: no cambia los pedidos ya hechos. */
export const useDeleteContact = (contactId: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async () => {
      await apiClient.delete(`${URL}/${contactId}`);
    },
    onSuccess: () => client.invalidateQueries({ queryKey: queryKeys.contacts.all }),
  });
};
