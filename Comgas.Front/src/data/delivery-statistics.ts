import type { Schemas } from 'libs/api/schemas';

/** Sin entregas reales todavía: la portada no muestra el contador hasta que las haya. */
export const DELIVERY_STATISTICS: Schemas['DeliveryStatisticsDto'] = {
  deliveredCylindersTotal: 0,
  deliveredCylindersLastWeek: 0,
};
