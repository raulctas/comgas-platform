import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import type { OpeningHour } from 'interfaces/catalog';
import type { ManagedMunicipality, ManagedPickupPoint } from 'interfaces/managed-pickup-points';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';
import { capitalize } from 'libs/format';
import { toPickupPoint } from 'queries/pickup-points/pickup-points.transformer';

const POINTS_KEY = ['management', 'pickup-points'];
const MUNICIPALITIES_KEY = ['management', 'municipalities'];

const toManagedPickupPoint = (dto: Schemas['ManagedPickupPointDto']): ManagedPickupPoint => ({
  // Los cupos se ven en su página.
  ...toPickupPoint({ ...dto, soldOutProductIds: [], lastItems: [], backOnSaleDates: [] }),
  isActive: dto.isActive,
  isMunicipalityActive: dto.isMunicipalityActive,
  openOrders: dto.openOrdersQuantity,
  rowVersion: dto.rowVersion,
});

/** Lo que se escribe de un punto. */
export type PickupPointInput = {
  name: string;
  address: string;
  directions: string | null;
  phone: string | null;
  openingHours: OpeningHour[];
  productIds: string[];
  isProvisional: boolean;
};

const toForm = (input: PickupPointInput): Schemas['PickupPointForm'] => ({
  name: input.name,
  address: input.address,
  directions: input.directions,
  phone: input.phone,
  openingHours: input.openingHours.map((day) => ({
    ...day,
    weekDay: capitalize(day.weekDay, 'en') as Schemas['WeekDay'],
  })),
  availableProductIds: input.productIds,
  isProvisional: input.isProvisional,
});

/** GET ~/management/pickup-points: también los cerrados; un gestor recibe solo los suyos. */
export const useManagedPickupPoints = () =>
  useQuery({
    queryKey: POINTS_KEY,
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ManagedPickupPointDto'][]>(
        '/management/pickup-points',
      );
      return data.map(toManagedPickupPoint);
    },
    // Al abrir un punto hace falta su versión actual.
    staleTime: 0,
  });

/** GET ~/management/municipalities: todos los de Cuba, con o sin servicio. */
export const useManagedMunicipalities = (enabled = true) =>
  useQuery({
    queryKey: MUNICIPALITIES_KEY,
    queryFn: async () => {
      const { data } = await apiClient.get<Schemas['ManagedMunicipalityDto'][]>(
        '/management/municipalities',
      );
      return data.map(
        (dto): ManagedMunicipality => ({
          id: dto.municipalityId,
          name: dto.municipalityName,
          provinceId: dto.provinceId,
          provinceName: dto.provinceName,
          isActive: dto.isActive,
          openPoints: dto.openPickupPointsQuantity,
          contracts: dto.contractsQuantity,
        }),
      );
    },
    enabled,
    staleTime: 0,
  });

/** Al terminar, bien o mal, se vuelven a pedir los puntos y los municipios, también los de la web pública. */
const useRefresh = () => {
  const client = useQueryClient();
  return () =>
    Promise.all(
      [POINTS_KEY, MUNICIPALITIES_KEY, queryKeys.pickupPoints.all, queryKeys.coverage.all].map(
        (queryKey) => client.invalidateQueries({ queryKey }),
      ),
    );
};

/** POST ~/management/pickup-points. */
export const useCreatePickupPoint = () =>
  useMutation({
    mutationFn: async ({
      municipalityId,
      ...input
    }: PickupPointInput & { municipalityId: string }) => {
      await apiClient.post('/management/pickup-points', {
        ...toForm(input),
        municipalityId,
      } satisfies Schemas['CreatePickupPointCommand']);
    },
    onSettled: useRefresh(),
  });

/** PUT ~/management/pickup-points/{id}. 409 si otra persona lo cambió antes. */
export const useUpdatePickupPoint = (pickupPointId: string) =>
  useMutation({
    mutationFn: async ({
      isActive,
      rowVersion,
      ...input
    }: PickupPointInput & { isActive: boolean; rowVersion: number }) => {
      await apiClient.put(`/management/pickup-points/${pickupPointId}`, {
        ...toForm(input),
        isActive,
        rowVersion,
      } satisfies Schemas['UpdatePickupPointCommand']);
    },
    onSettled: useRefresh(),
  });

/** PUT ~/management/municipalities/{id}/coverage: da o quita el servicio. */
export const useUpdateCoverage = () =>
  useMutation({
    mutationFn: async ({ id, isActive }: { id: string; isActive: boolean }) => {
      await apiClient.put(`/management/municipalities/${id}/coverage`, {
        isActive,
      } satisfies Schemas['UpdateMunicipalityCoverageCommand']);
    },
    onSettled: useRefresh(),
  });
