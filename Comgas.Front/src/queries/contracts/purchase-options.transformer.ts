import type { PurchaseOptions } from 'interfaces/catalog';
import type { Schemas } from 'libs/api/schemas';
import { toMoney, toProductType } from 'queries/catalog/catalog.transformer';

export const toPurchaseOptions = (dto: Schemas['ContractPurchaseOptionsDto']): PurchaseOptions => ({
  contractNumber: dto.contractNumber,
  segment: dto.segment === 'Business' ? 'business' : 'family',
  holderMaskedName: dto.holderMaskedName,
  municipalityId: dto.municipalityId,
  municipalityName: dto.municipalityName,
  provinceId: dto.provinceId,
  provinceName: dto.provinceName,
  suggestedPickupPointId: dto.suggestedPickupPointId ?? null,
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
