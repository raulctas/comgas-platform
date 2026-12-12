import { useQuery } from '@tanstack/react-query';

import { queryKeys } from 'constants/query-keys';

import { toMunicipality, toProvince } from './coverage.transformer';
import { getMunicipalities, getProvinces } from './get-coverage';

const COVERAGE_STALE_TIME = 10 * 60_000;

export const useProvinces = () =>
  useQuery({
    queryKey: queryKeys.coverage.provinces(),
    queryFn: async () => (await getProvinces()).map(toProvince),
    staleTime: COVERAGE_STALE_TIME,
  });

/** Municipios de la provincia elegida; no pide nada hasta que hay provincia. */
export const useMunicipalities = (provinceId: string | undefined) =>
  useQuery({
    queryKey: queryKeys.coverage.municipalities(provinceId ?? ''),
    queryFn: async () => (await getMunicipalities(provinceId!)).map(toMunicipality),
    enabled: Boolean(provinceId),
    staleTime: COVERAGE_STALE_TIME,
  });
