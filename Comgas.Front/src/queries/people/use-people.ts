import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type { AccountAction, CustomerStatus } from 'interfaces/people';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import { toCustomerPage, toManagers } from './people.transformer';

/** Como se llaman en la API. */
export type PeopleGroup = 'customers' | 'staff-members';

const CUSTOMERS_PAGE_SIZE = 20;

/** GET ~/management/customers: los clientes por nombre. */
export const useCustomers = ({
  search,
  status,
  pickupPointId,
  pageIndex,
}: {
  search: string;
  status?: CustomerStatus;
  pickupPointId: string;
  pageIndex: number;
}) =>
  useQuery({
    queryKey: ['management', 'customers', search, status, pickupPointId, pageIndex],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['CustomerSummaryPageDto']>(
        '/management/customers',
        {
          params: {
            search: search || undefined,
            status,
            pickupPointId: pickupPointId || undefined,
            pageIndex,
            pageSize: CUSTOMERS_PAGE_SIZE,
          },
        },
      );
      return toCustomerPage(data);
    },
    placeholderData: keepPreviousData,
  });

/** GET ~/management/staff-members: gestores y administradores (solo administradores). */
export const useManagers = () =>
  useQuery({
    queryKey: ['management', 'staff-members'],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['StaffMemberDto'][]>(
        '/management/staff-members',
      );
      return toManagers(data);
    },
  });

/** Al terminar, bien o mal, se vuelve a pedir la lista. */
const useRefresh = (group: PeopleGroup) => {
  const client = useQueryClient();
  return () => client.invalidateQueries({ queryKey: ['management', group] });
};

export type CustomerInput = Schemas['InviteCustomerCommand'];
export type ManagerInput = Schemas['UpdateStaffMemberCommand'];

/** Sin `userId`, da de alta y envía la invitación (POST); con él, corrige los datos (PUT). */
const useSave = <Input>(group: PeopleGroup, userId?: string) =>
  useMutation({
    mutationFn: async (input: Input) => {
      await (userId
        ? apiClient.put(`/management/${group}/${userId}`, input)
        : apiClient.post(`/management/${group}`, input));
    },
    onSettled: useRefresh(group),
  });

export const useSaveCustomer = (userId?: string) => useSave<CustomerInput>('customers', userId);

export const useSaveManager = (userId?: string) =>
  useSave<ManagerInput & { languageCode?: string }>('staff-members', userId);

/** Las acciones sobre una cuenta que no necesitan formulario. */
export const useAccountAction = (group: PeopleGroup, userId: string) =>
  useMutation({
    mutationFn: async (action: AccountAction) => {
      const url = `/management/${group}/${userId}`;
      const requests: Record<AccountAction, () => Promise<unknown>> = {
        resendInvitation: () => apiClient.post(`${url}/invitations`),
        confirmEmail: () => apiClient.post(`${url}/email-confirmation`),
        disableTwoFactor: () => apiClient.delete(`${url}/two-factor`),
        block: () => apiClient.put(`${url}/access`, { isActive: false }),
        unblock: () => apiClient.put(`${url}/access`, { isActive: true }),
        delete: () => apiClient.delete(url),
      };
      await requests[action]();
    },
    onSettled: useRefresh(group),
  });
