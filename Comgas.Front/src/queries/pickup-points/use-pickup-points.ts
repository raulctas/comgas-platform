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
