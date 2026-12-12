import type { Schemas } from 'libs/api/schemas';

import { MUNICIPALITIES, PROVINCES } from './coverage';
import { PICKUP_POINTS } from './pickup-points';

/** Contrato simulado, con lo necesario para calcular lo que puede comprar. */
export interface MockContract {
  contractNumber: string;
  segment: Schemas['CustomerSegment'];
  status: Schemas['ContractStatus'];
  holderMaskedName: string;
  municipalityName: string;
  heldCylindersQuantity: number;
  /** Último punto elegido; si no hay, se sugiere el primero del municipio. */
  lastPickupPointCode?: string;
}

/** Límite provisional de cilindros por contrato (Definición general, Compra). */
export const CYLINDER_LIMITS: Record<Schemas['CustomerSegment'], number> = {
  Family: 2,
  Business: 10,
};

/** Unidades máximas por línea de pedido (OrderLineInput.itemsQuantity, provisional). */
export const MAX_ITEMS_PER_LINE = 10;

/**
 * Contratos de ejemplo de la demostración (F1-13): uno por cada caso de la compra.
 * Se muestran en la propia página para poder probarla.
 */
export const CONTRACTS: MockContract[] = [
  {
    contractNumber: 'CG-2027-000101-4',
    segment: 'Family',
    status: 'Active',
    holderMaskedName: 'M. Pérez G.',
    municipalityName: 'Cruces',
    heldCylindersQuantity: 0,
  },
  {
    contractNumber: 'CG-2027-000102-2',
    segment: 'Family',
    status: 'Active',
    holderMaskedName: 'Y. Rodríguez L.',
    municipalityName: 'Abreus',
    heldCylindersQuantity: 2,
    lastPickupPointCode: 'CFG-ABR',
  },
  {
    contractNumber: 'CG-2027-000103-0',
    segment: 'Business',
    status: 'Active',
    holderMaskedName: 'Hostal La Ceiba (A. Díaz M.)',
    municipalityName: 'Boyeros',
    heldCylindersQuantity: 3,
  },
  {
    contractNumber: 'CG-2027-000104-9',
    segment: 'Family',
    status: 'Suspended',
    holderMaskedName: 'R. Gómez P.',
    municipalityName: 'Trinidad',
    heldCylindersQuantity: 1,
  },
];

/** Número con formato válido que no existe, para probar el aviso. */
export const UNKNOWN_CONTRACT_NUMBER = 'CG-2027-999999-1';

/** Datos de ubicación del contrato y punto sugerido. */
export const contractLocation = (contract: MockContract) => {
  const municipality = MUNICIPALITIES.find(({ name }) => name === contract.municipalityName)!;
  const province = PROVINCES.find(({ provinceId }) => provinceId === municipality.provinceId)!;
  const suggested =
    PICKUP_POINTS.find(({ code }) => code === contract.lastPickupPointCode) ??
    PICKUP_POINTS.find(({ municipalityId }) => municipalityId === municipality.municipalityId);
  return { municipality, province, suggestedPickupPointId: suggested?.pickupPointId ?? null };
};
