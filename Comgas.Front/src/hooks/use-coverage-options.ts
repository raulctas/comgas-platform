import { useTranslation } from 'react-i18next';

import { useMunicipalities, useProvinces } from 'queries/coverage';

/**
 * Provincias y municipios para buscar un punto de entrega: solo se ofrecen las provincias con
 * servicio y los municipios con puntos.
 */
export const useCoverageOptions = (provinceId: string) => {
  const { t } = useTranslation();
  const provinces = useProvinces();
  const municipalities = useMunicipalities(provinceId || undefined);

  return {
    provinces,
    municipalities,
    provinceOptions: (provinces.data ?? [])
      .filter(({ hasCoverage }) => hasCoverage)
      .map(({ id, name }) => ({ value: id, label: name })),
    municipalityOptions: (municipalities.data ?? [])
      .filter(({ pickupPointsQuantity }) => pickupPointsQuantity > 0)
      .map(({ id, name, pickupPointsQuantity }) => ({
        value: id,
        label: t('home.pickupFinder.municipalityOption', { name, count: pickupPointsQuantity }),
      })),
  };
};
