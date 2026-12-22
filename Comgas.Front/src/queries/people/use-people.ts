import { keepPreviousData, useQuery } from '@tanstack/react-query';

import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

import { toCustomerPage, toManagers } from './people.transformer';

const CUSTOMERS_PAGE_SIZE = 20;

/** GET ~/management/customers: los clientes por nombre. */
export const useCustomers = ({ search, pageIndex }: { search: string; pageIndex: number }) =>
  useQuery({
    queryKey: ['management', 'customers', search, pageIndex],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['CustomerSummaryPageDto']>(
        '/management/customers',
        { params: { search: search || undefined, pageIndex, pageSize: CUSTOMERS_PAGE_SIZE } },
      );
      return toCustomerPage(data);
    },
    placeholderData: keepPreviousData,
  });

/** GET ~/management/staff-members: los gestores (solo administradores). */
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
