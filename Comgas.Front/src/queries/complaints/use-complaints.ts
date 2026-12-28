import { keepPreviousData, useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import type {
  Complaint,
  ComplaintStatus,
  ComplaintType,
  PointComplaints,
} from 'interfaces/complaints';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import type { DateRange } from 'libs/date-range';

const COMPLAINTS_KEY = ['management', 'complaints'];

/** POST ~/complaints: con o sin cuenta. Devuelve su número. */
export const useSubmitComplaint = () =>
  useMutation({
    mutationFn: async (command: Schemas['SubmitComplaintCommand']) => {
      const { data } = await apiClient.post<Schemas['TrackingCodeDto']>('/complaints', command);
      return data.trackingCode;
    },
  });

const toComplaint = (dto: Schemas['ComplaintDto']): Complaint => ({
  id: dto.complaintId,
  trackingCode: dto.trackingCode,
  type: dto.type,
  status: dto.status,
  pointName: dto.pickupPointName ?? null,
  reservationCode: dto.reservationCode ?? null,
  hasOrder: dto.hasOrder,
  message: dto.message,
  senderName: dto.senderName,
  senderEmail: dto.senderEmail,
  createdAt: dto.createdAt,
  answeredAt: dto.answeredAt ?? null,
  answeredByName: dto.answeredByName ?? null,
});

/** GET ~/management/complaints: las más recientes primero (gerencia comercial y administradores). */
export const useComplaints = ({
  from,
  to,
  ...filters
}: DateRange & {
  pickupPointId: string;
  type?: ComplaintType;
  status?: ComplaintStatus;
  pageIndex: number;
}) =>
  useQuery({
    queryKey: [...COMPLAINTS_KEY, 'list', filters, from, to],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ComplaintPageDto']>('/management/complaints', {
        params: {
          ...filters,
          pickupPointId: filters.pickupPointId || undefined,
          from: from || undefined,
          to: to || undefined,
        },
      });
      return {
        items: data.items.map(toComplaint),
        totalCount: data.totalCount,
        totalPages: data.totalPages,
      };
    },
    placeholderData: keepPreviousData,
  });

/** GET ~/management/complaints/statistics: por punto; sin fechas, desde el principio. */
export const useComplaintStatistics = ({ from, to }: DateRange) =>
  useQuery({
    queryKey: [...COMPLAINTS_KEY, 'statistics', from, to],
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['PickupPointComplaintsDto'][]>(
        '/management/complaints/statistics',
        { params: { from: from || undefined, to: to || undefined } },
      );
      return data.map(
        (dto): PointComplaints => ({
          pointId: dto.pickupPointId ?? null,
          pointName: dto.pickupPointName ?? null,
          complaints: dto.complaintsQuantity,
          suggestions: dto.suggestionsQuantity,
          open: dto.openQuantity,
        }),
      );
    },
    placeholderData: keepPreviousData,
  });

/** PUT ~/management/complaints/{id}/status: respondida, o sin responder otra vez. */
export const useSetComplaintStatus = (id: string) => {
  const client = useQueryClient();
  return useMutation({
    mutationFn: async (status: ComplaintStatus) => {
      const command: Schemas['SetComplaintStatusCommand'] = { status };
      await apiClient.put(`/management/complaints/${id}/status`, command);
    },
    onSuccess: () => client.invalidateQueries({ queryKey: COMPLAINTS_KEY }),
  });
};
