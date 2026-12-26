import type { LocalizedText, Money, ProductType } from './catalog';

export interface ManagedProduct {
  productId: string;
  slug: string;
  name: LocalizedText;
  description: LocalizedText;
  type: ProductType;
  price: Money;
  /** false: no se vende, pero sigue en el panel. */
  isActive: boolean;
  rowVersion: number;
}

export interface ProductChange {
  id: string;
  name: LocalizedText;
  changedAt: string;
  authorName: string | null;
  /** Cambió el precio… */
  price: { from: Money; to: Money } | null;
  /** …o si se vende. */
  isActiveTo: boolean | null;
}
