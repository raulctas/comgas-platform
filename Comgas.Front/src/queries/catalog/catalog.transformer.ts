import type { Money, Product, ProductType } from 'interfaces/catalog';
import type { Schemas } from 'libs/api/schemas';

const PRODUCT_TYPES: Record<Schemas['ProductType'], ProductType> = {
  NewCylinderWithGas: 'newCylinder',
  Refill: 'refill',
  InstallationModule: 'installationModule',
};

export const toProductType = (type: Schemas['ProductType']): ProductType => PRODUCT_TYPES[type];

export const toMoney = ({ amount, currencyId }: Schemas['Money']): Money => ({
  amount,
  currency: currencyId,
});

export const toProduct = (dto: Schemas['ProductDto']): Product => ({
  id: dto.productId,
  slug: dto.slug,
  name: dto.name,
  description: dto.description,
  type: toProductType(dto.type),
  price: toMoney(dto.price),
  weightKilograms: dto.weightKilograms ?? null,
});
