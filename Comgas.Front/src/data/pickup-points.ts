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
    pickupPointId: '6b11e32d-5f10-57b3-a855-d67e465b5c0b',
    municipality: 'Aguada de Pasajeros',
    code: 'CFG-AGU',
    weekDays: ['Monday', 'Thursday'],
  },
  {
    pickupPointId: '5f502a55-3703-5b9f-9c56-2fee804c6fa6',
    municipality: 'Rodas',
    code: 'CFG-ROD',
    weekDays: ['Monday', 'Thursday'],
  },
  {
    pickupPointId: '110aa8ea-b66d-5985-be85-6b564f99c823',
    municipality: 'Lajas',
    code: 'CFG-LAJ',
    weekDays: ['Tuesday'],
  },
  {
    pickupPointId: '9dae5230-867e-5738-aea8-8b3e54fc853a',
    municipality: 'Cruces',
    code: 'CFG-CRU',
    weekDays: ['Tuesday'],
  },
  // Segundo punto de ejemplo en Cruces, sin módulos de instalación, para probar que
  // la compra solo deja elegir los puntos que ofrecen todo lo seleccionado.
  {
    pickupPointId: 'f3ca61ec-58a5-5eb1-880f-8ded2ea8f309',
    municipality: 'Cruces',
    code: 'CFG-CRU-MT',
    name: 'COMGAS Mal Tiempo',
    weekDays: ['Tuesday', 'Friday'],
    productIds: PRODUCTS.filter(({ type }) => type !== 'InstallationModule').map(
      ({ productId }) => productId,
    ),
  },
  {
    pickupPointId: 'c148eec6-ad6b-508c-b2ee-0e1b4122dfb8',
    municipality: 'Palmira',
    code: 'CFG-PAL',
    weekDays: ['Tuesday'],
  },
  {
    pickupPointId: '3b7f72fe-9756-5bc1-8915-898bd1d4387b',
    municipality: 'Abreus',
    code: 'CFG-ABR',
    weekDays: ['Wednesday', 'Friday'],
  },
  {
    pickupPointId: '67335a80-65d4-5d72-8556-ced5fdeceb78',
    municipality: 'Cumanayagua',
    code: 'CFG-CUM',
    weekDays: ['Saturday'],
  },
  {
    pickupPointId: 'eefd66d4-0002-58ef-8d60-a85dacb7f558',
    municipality: 'Cienfuegos',
    code: 'CFG-CFG',
    weekDays: MONDAY_TO_SATURDAY,
  },
  {
    pickupPointId: 'e1773daf-0fe2-5c95-aef4-59cb33bbd493',
    municipality: 'Trinidad',
    code: 'SSP-TRI',
    weekDays: MONDAY_TO_SATURDAY,
  },
  {
    pickupPointId: 'f35d212f-a77e-59a7-978b-c3a4a5b48de9',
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
      isProvisional: true,
    };
  },
);
