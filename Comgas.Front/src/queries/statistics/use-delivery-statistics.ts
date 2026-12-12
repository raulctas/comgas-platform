import { useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';
import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/** GET ~/delivery-statistics: cilindros entregados, para la prueba social de la portada. */
export const getDeliveryStatistics = async () => {
  const { data } = await apiClient.get<Schemas['DeliveryStatisticsDto']>('/delivery-statistics');
  return data;
};

export const useDeliveryStatistics = () =>
  useQuery({
    queryKey: queryKeys.statistics.deliveries(),
    queryFn: async () => {
      const { deliveredCylindersTotal, deliveredCylindersLastWeek } = await getDeliveryStatistics();
      return { total: deliveredCylindersTotal, lastWeek: deliveredCylindersLastWeek };
    },
    staleTime: 10 * 60_000,
  });
