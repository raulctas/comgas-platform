import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

export interface PickupPointsFilters {
  provinceId?: string;
  municipalityId?: string;
  /** Solo los puntos que ofrecen este servicio. */
  productId?: string;
}

/** GET ~/pickup-points: puntos activos, todos o los de una provincia o un municipio. */
export const getPickupPoints = async (filters: PickupPointsFilters) => {
  const { data } = await apiClient.get<Schemas['PickupPointDto'][]>('/pickup-points', {
    params: filters,
  });
  return data;
};
