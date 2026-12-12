import { apiClient } from 'libs/api/api-client';
import type { Schemas } from 'libs/api/schemas';

/** GET ~/provinces: las provincias, con si tienen algún punto de entrega. */
export const getProvinces = async () => {
  const { data } = await apiClient.get<Schemas['ProvinceDto'][]>('/provinces');
  return data;
};

/** GET ~/provinces/{provinceId}/municipalities: municipios de una provincia. */
export const getMunicipalities = async (provinceId: string) => {
  const { data } = await apiClient.get<Schemas['MunicipalityDto'][]>(
    `/provinces/${encodeURIComponent(provinceId)}/municipalities`,
  );
  return data;
};
