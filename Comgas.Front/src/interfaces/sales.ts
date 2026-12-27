import type { LocalizedText, Money } from './catalog';

/** Lo que queda a la venta de un producto en un punto. */
export interface SalesQuota {
  pointId: string;
  pointName: string;
  provinceName: string;
  isPointActive: boolean;
  productId: string;
  productName: LocalizedText;
  /** null si nadie ha puesto el cupo: no se vende. */
  available: number | null;
  awaitingPayment: number;
  sold: number;
  /** Agotado: el día que se prevé volver a venderlo (`yyyy-MM-dd`); null si no se sabe. */
  backOnSaleOn: string | null;
  rowVersion: number | null;
}

export interface SalesQuotaChange {
  id: string;
  pointName: string;
  productName: LocalizedText;
  changedAt: string;
  authorName: string | null;
  /** null la primera vez. */
  from: number | null;
  to: number;
  backOnSaleOn: string | null;
}

/** Lo vendido en un punto. */
export interface PointSales {
  pointId: string;
  pointName: string;
  provinceName: string;
  orders: number;
  amount: Money;
  products: { productId: string; name: LocalizedText; quantity: number }[];
}

export type SalesPeriodUnit = 'Week' | 'Month';

export interface SalesFigures {
  orders: number;
  units: number;
  amount: Money;
}

/** La evolución de las ventas; el último periodo es el actual, a medias. */
export interface SalesStatistics {
  /** startsOn: `yyyy-MM-dd`. */
  periods: { startsOn: string; figures: SalesFigures }[];
  total: SalesFigures;
  /** Lo mismo justo antes, hasta el mismo momento. */
  previous: SalesFigures;
  products: { productId: string; name: LocalizedText; quantity: number; previous: number }[];
}
