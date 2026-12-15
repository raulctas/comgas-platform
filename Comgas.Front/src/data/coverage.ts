import type { Schemas } from 'libs/api/schemas';

/**
 * Cobertura provisional (Datos iniciales y protección de datos): las 16 provincias de
 * Cuba; de las provincias con cobertura, todos sus municipios, con o sin puntos de
 * entrega. El resto de municipios se añadirán cuando el cliente los confirme.
 */
export interface MockProvince {
  provinceId: Schemas['Guid'];
  name: string;
}

export interface MockMunicipality {
  municipalityId: Schemas['Guid'];
  provinceId: Schemas['Guid'];
  name: string;
  hasCoverage: boolean;
}

export const PROVINCES: MockProvince[] = [
  { provinceId: '0193e2c0-0000-7000-8000-000000000001', name: 'Pinar del Río' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000002', name: 'Artemisa' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000003', name: 'La Habana' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000004', name: 'Mayabeque' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000005', name: 'Matanzas' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000006', name: 'Cienfuegos' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000007', name: 'Villa Clara' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000008', name: 'Sancti Spíritus' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000009', name: 'Ciego de Ávila' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000010', name: 'Camagüey' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000011', name: 'Las Tunas' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000012', name: 'Holguín' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000013', name: 'Granma' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000014', name: 'Santiago de Cuba' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000015', name: 'Guantánamo' },
  { provinceId: '0193e2c0-0000-7000-8000-000000000016', name: 'Isla de la Juventud' },
];

export const MUNICIPALITIES: MockMunicipality[] = [
  // Con puntos de entrega
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000002',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Aguada de Pasajeros',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000008',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Rodas',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000006',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Lajas',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000004',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Cruces',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000007',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Palmira',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000001',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Abreus',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000005',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Cumanayagua',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000600000003',
    provinceId: '0193e2c0-0000-7000-8000-000000000006',
    name: 'Cienfuegos',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000007',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Trinidad',
    hasCoverage: true,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000002',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Boyeros',
    hasCoverage: true,
  },
  // Sin puntos de entrega todavía (de las provincias con cobertura)
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000008',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Yaguajay',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000003',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Jatibonico',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000006',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Taguasco',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000001',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Cabaiguán',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000002',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Fomento',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000005',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'Sancti Spíritus',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000800000004',
    provinceId: '0193e2c0-0000-7000-8000-000000000008',
    name: 'La Sierpe',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000012',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Playa',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000013',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Plaza de la Revolución',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000003',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Centro Habana',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000009',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'La Habana Vieja',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000014',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Regla',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000008',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'La Habana del Este',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000007',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Guanabacoa',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000015',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'San Miguel del Padrón',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000006',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Diez de Octubre',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000004',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Cerro',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000011',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Marianao',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000010',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'La Lisa',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000001',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Arroyo Naranjo',
    hasCoverage: false,
  },
  {
    municipalityId: '0193e2c0-0001-7000-8000-000300000005',
    provinceId: '0193e2c0-0000-7000-8000-000000000003',
    name: 'Cotorro',
    hasCoverage: false,
  },
];
