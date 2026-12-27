import type { SalesPeriodUnit } from 'interfaces/sales';

/** Los periodos de las estadísticas; sus nombres, en sales.statistics.periods. */
export const PERIODS: Record<string, { unit: SalesPeriodUnit; count: number }> = {
  '4w': { unit: 'Week', count: 4 },
  '12w': { unit: 'Week', count: 12 },
  '6m': { unit: 'Month', count: 6 },
  '12m': { unit: 'Month', count: 12 },
};
export const DEFAULT_PERIOD = '12w';
