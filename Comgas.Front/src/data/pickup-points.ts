import type { Schemas } from 'libs/api/schemas';

import { MUNICIPALITIES, PROVINCES } from './coverage';
import { PRODUCTS } from './products';

/** Punto de entrega simulado: el DTO de la API más los ids para poder filtrar. */
export type MockPickupPoint = Schemas['PickupPointDto'] & {
  provinceId: Schemas['Guid'];
  municipalityId: Schemas['Guid'];
};

type WeekDay = Schemas['WeekDay'];

/** Horario provisional de 8:00 a 16:00 (hora de Cuba) en los días indicados. */
const openOn = (weekDays: WeekDay[]): Schemas['OpeningHourDto'][] =>
  weekDays.map((weekDay) => ({ weekDay, opensAt: '08:00', closesAt: '16:00' }));

const ALL_PRODUCTS = PRODUCTS.map(({ productId }) => productId);

const MONDAY_TO_SATURDAY: WeekDay[] = [
  'Monday',
  'Tuesday',
  'Wednesday',
  'Thursday',
  'Friday',
  'Saturday',
];

/**
 * Un punto de entrega provisional por municipio con cobertura (dos en Cruces), con los días de la
 * tabla de distribución del 11 de diciembre (versión B). Dirección, teléfono y
 * horario reales pendientes del cliente (Preguntas al cliente, Entrega).
 */
const PROVISIONAL_POINTS: {
  pickupPointId: string;
  municipality: string;
  code: string;
  weekDays: WeekDay[];
  /** Por defecto, "COMGAS <municipio>". */
  name?: string;
  /** Por defecto, todos los servicios. */
  productIds?: string[];
}[] = [
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000001',
    municipality: 'Aguada de Pasajeros',
    code: 'CFG-AGU',
    weekDays: ['Monday', 'Thursday'],
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000002',
    municipality: 'Rodas',
    code: 'CFG-ROD',
    weekDays: ['Monday', 'Thursday'],
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000003',
    municipality: 'Lajas',
    code: 'CFG-LAJ',
    weekDays: ['Tuesday'],
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000004',
    municipality: 'Cruces',
    code: 'CFG-CRU',
    weekDays: ['Tuesday'],
  },
  // Segundo punto de ejemplo en Cruces, sin módulos de instalación, para probar que
  // la compra solo deja elegir los puntos que ofrecen todo lo seleccionado.
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000005',
    municipality: 'Cruces',
    code: 'CFG-CRU-MT',
    name: 'COMGAS Mal Tiempo',
    weekDays: ['Tuesday', 'Friday'],
    productIds: PRODUCTS.filter(({ type }) => type !== 'InstallationModule').map(
      ({ productId }) => productId,
    ),
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000006',
    municipality: 'Palmira',
    code: 'CFG-PAL',
    weekDays: ['Tuesday'],
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000007',
    municipality: 'Abreus',
    code: 'CFG-ABR',
    weekDays: ['Wednesday', 'Friday'],
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000008',
    municipality: 'Cumanayagua',
    code: 'CFG-CUM',
    weekDays: ['Saturday'],
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000009',
    municipality: 'Cienfuegos',
    code: 'CFG-CFG',
    weekDays: MONDAY_TO_SATURDAY,
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000010',
    municipality: 'Trinidad',
    code: 'SSP-TRI',
    weekDays: MONDAY_TO_SATURDAY,
  },
  {
    pickupPointId: '0193e2c0-0003-7000-8000-000000000011',
    municipality: 'Boyeros',
    code: 'HAB-BOY',
    weekDays: MONDAY_TO_SATURDAY,
  },
];

export const PICKUP_POINTS: MockPickupPoint[] = PROVISIONAL_POINTS.map(
  ({ pickupPointId, municipality, code, weekDays, name, productIds }) => {
    const municipalityData = MUNICIPALITIES.find(({ name }) => name === municipality)!;
    const province = PROVINCES.find(
      ({ provinceId }) => provinceId === municipalityData.provinceId,
    )!;
    return {
      pickupPointId,
      code,
      name: name ?? `COMGAS ${municipality}`,
      provinceId: province.provinceId,
      provinceName: province.name,
      municipalityId: municipalityData.municipalityId,
      municipalityName: municipality,
      address: `Dirección pendiente de confirmar, ${municipality}`,
      directions: null,
      phone: null,
      latitude: null,
      longitude: null,
      openingHours: openOn(weekDays),
      availableProductIds: productIds ?? ALL_PRODUCTS,
      soldOutProductIds: [],
      lastItems: [],
      backOnSaleDates: [],
      isProvisional: true,
    };
  },
);
