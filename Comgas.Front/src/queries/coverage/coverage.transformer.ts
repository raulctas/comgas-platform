import type { Municipality, Province } from 'interfaces/catalog';
import type { Schemas } from 'libs/api/schemas';

export const toProvince = (dto: Schemas['ProvinceDto']): Province => ({
  id: dto.provinceId,
  name: dto.name,
  hasCoverage: dto.hasCoverage,
});

export const toMunicipality = (dto: Schemas['MunicipalityDto']): Municipality => ({
  id: dto.municipalityId,
  name: dto.name,
  hasCoverage: dto.hasCoverage,
  pickupPointsQuantity: dto.pickupPointsQuantity,
});
