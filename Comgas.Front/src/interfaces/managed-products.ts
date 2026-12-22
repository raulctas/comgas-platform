import type { Money } from './catalog';

export interface ManagedProduct {
  productId: string;
  slug: string;
  price: Money;
  /** false: no se vende, pero sigue en el panel. */
  isActive: boolean;
  rowVersion: number;
}

export interface ProductChange {
  id: string;
  slug: string;
  changedAt: string;
  authorName: string | null;
  /** Cambió el precio… */
  price: { from: Money; to: Money } | null;
  /** …o si se vende. */
  isActiveTo: boolean | null;
}
