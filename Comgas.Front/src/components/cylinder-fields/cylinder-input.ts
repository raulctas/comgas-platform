import type { TFunction } from 'i18next';

import type { Schemas } from 'libs/api/schemas';

/** Los límites de la API. */
const GROSS_WEIGHT = { min: 5, max: 40 };
const TARE_WEIGHT = { min: 5, max: 30 };

/** Un cilindro lleno que se entrega, tal como se escribe. */
export type CylinderInput = { serialNumber: string; grossWeight: string; tareWeight: string };

export const EMPTY_CYLINDER: CylinderInput = { serialNumber: '', grossWeight: '', tareWeight: '' };

/** Peso escrito con coma o con punto, o null si no es un número dentro de los límites. */
const parseWeight = (text: string, { min, max }: { min: number; max: number }) => {
  const weight = Number(text.trim().replace(',', '.'));
  return text.trim() && weight >= min && weight <= max ? weight : null;
};

export const cylinderErrors = (cylinder: CylinderInput, t: TFunction) => ({
  serialNumber: !cylinder.serialNumber.trim() && t('deliverOrder.errors.serial'),
  grossWeight:
    parseWeight(cylinder.grossWeight, GROSS_WEIGHT) === null &&
    t('deliverOrder.errors.weight', GROSS_WEIGHT),
  tareWeight:
    cylinder.tareWeight.trim() !== '' &&
    parseWeight(cylinder.tareWeight, TARE_WEIGHT) === null &&
    t('deliverOrder.errors.weight', TARE_WEIGHT),
});

export const hasCylinderErrors = (cylinder: CylinderInput, t: TFunction) =>
  Object.values(cylinderErrors(cylinder, t)).some(Boolean);

export const toDeliveredCylinder = (
  cylinder: CylinderInput,
): Schemas['DeliveredCylinderInput'] => ({
  serialNumber: cylinder.serialNumber.trim(),
  grossWeightKilograms: parseWeight(cylinder.grossWeight, GROSS_WEIGHT) ?? 0,
  tareWeightKilograms: parseWeight(cylinder.tareWeight, TARE_WEIGHT),
});
