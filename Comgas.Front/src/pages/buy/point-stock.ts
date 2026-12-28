import type { PickupPoint, PurchaseOptions } from 'interfaces/catalog';

/** Cuántas unidades se pueden pedir en ese punto. Si quedan de sobra para un pedido, no hay límite. */
export const stockAt = (point: PickupPoint, productId: string) =>
  !point.productIds.includes(productId) || point.soldOutProductIds.includes(productId)
    ? 0
    : point.lastItems[productId] ?? Infinity;

/** Lo que el cliente puede comprar en ese punto; sin punto todavía, lo que podría en cualquiera. */
export const optionsAt = (options: PurchaseOptions, point?: PickupPoint): PurchaseOptions =>
  point
    ? {
        ...options,
        options: options.options.map((option) => ({
          ...option,
          maxQuantity: Math.min(option.maxQuantity, stockAt(point, option.productId)),
        })),
      }
    : options;
