import { useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';

import { getPickupPoints, PickupPointsFilters } from './get-pickup-points';
import { toPickupPoint } from './pickup-points.transformer';

/** Puntos de entrega; no pide nada hasta tener provincia o municipio. */
export const usePickupPoints = (filters: PickupPointsFilters) =>
  useQuery({
    queryKey: queryKeys.pickupPoints.list(filters),
    queryFn: async () => (await getPickupPoints(filters)).map(toPickupPoint),
    enabled: Boolean(filters.provinceId || filters.municipalityId),
    staleTime: 5 * 60_000,
  });

/** Todos los puntos abiertos, para elegir uno al comprar. */
export const useAllPickupPoints = () =>
  useQuery({
    queryKey: queryKeys.pickupPoints.everywhere(),
    queryFn: async () => (await getPickupPoints({})).map(toPickupPoint),
    // Lo agotado cambia con cada compra.
    staleTime: 30_000,
  });
