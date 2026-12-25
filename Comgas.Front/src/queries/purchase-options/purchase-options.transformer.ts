import type { PurchaseOptions } from 'interfaces/catalog';
import type { Schemas } from 'libs/api/schemas';
import { toMoney, toProductType } from 'queries/catalog/catalog.transformer';

export const toPurchaseOptions = (dto: Schemas['PurchaseOptionsDto']): PurchaseOptions => ({
  hasBought: dto.hasContract,
  suggestedPickupPointId: dto.suggestedPickupPointId,
  suggestedContactId: dto.suggestedContactId,
  heldCylinders: dto.heldCylindersQuantity,
  options: dto.options.map((option) => ({
    productId: option.productId,
    slug: option.slug,
    type: toProductType(option.type),
    price: toMoney(option.price),
    maxQuantity: option.maxItemsQuantity,
  })),
  isPaymentAvailable: dto.isPaymentAvailable,
});
