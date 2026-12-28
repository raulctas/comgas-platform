import type { OpeningHour, PickupPoint, WeekDay } from 'interfaces/catalog';
import type { Schemas } from 'libs/api/schemas';

const WEEK_ORDER: WeekDay[] = [
  'monday',
  'tuesday',
  'wednesday',
  'thursday',
  'friday',
  'saturday',
  'sunday',
];

const toOpeningHour = ({ weekDay, opensAt, closesAt }: Schemas['OpeningHourDto']): OpeningHour => ({
  weekDay: weekDay.toLowerCase() as WeekDay,
  opensAt,
  closesAt,
});

export const toPickupPoint = (dto: Schemas['PickupPointDto']): PickupPoint => ({
  id: dto.pickupPointId,
  code: dto.code,
  name: dto.name,
  provinceName: dto.provinceName,
  municipalityName: dto.municipalityName,
  address: dto.address,
  directions: dto.directions ?? null,
  phone: dto.phone ?? null,
  location:
    dto.latitude != null && dto.longitude != null
      ? { latitude: dto.latitude, longitude: dto.longitude }
      : null,
  openingHours: dto.openingHours
    .map(toOpeningHour)
    .sort((a, b) => WEEK_ORDER.indexOf(a.weekDay) - WEEK_ORDER.indexOf(b.weekDay)),
  productIds: dto.availableProductIds,
  soldOutProductIds: dto.soldOutProductIds,
  lastItems: Object.fromEntries(
    dto.lastItems.map(({ productId, itemsQuantity }) => [productId, itemsQuantity]),
  ),
  backOnSale: Object.fromEntries(
    dto.backOnSaleDates.map(({ productId, backOnSaleOn }) => [productId, backOnSaleOn]),
  ),
  isProvisional: dto.isProvisional,
});
