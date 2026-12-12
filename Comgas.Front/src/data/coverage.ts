import type { Schemas } from 'libs/api/schemas';

/**
 * Cobertura provisional (Datos iniciales y protección de datos): las 16 provincias de
 * Cuba y los municipios donde COMGAS SURL entrega hoy. Los municipios sin puntos de
 * entrega se añadirán cuando el cliente los confirme.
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
  { provinceId: '9a5c3553-74d1-57dd-941b-3b491cb6ab89', name: 'Pinar del Río' },
  { provinceId: 'eb8c2858-3a20-533d-80a8-2293b1004038', name: 'Artemisa' },
  { provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a', name: 'La Habana' },
  { provinceId: '8503ef20-4297-5130-8491-cd828d092bd2', name: 'Mayabeque' },
  { provinceId: '9e7885c0-ff23-58b3-a273-77a6d672fd32', name: 'Matanzas' },
  { provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4', name: 'Cienfuegos' },
  { provinceId: 'b39ffb91-ee69-5248-a7d4-1f19e8875768', name: 'Villa Clara' },
  { provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379', name: 'Sancti Spíritus' },
  { provinceId: 'c82e93b1-c006-5310-a3ee-4eef5f621e95', name: 'Ciego de Ávila' },
  { provinceId: 'fb5ca058-c197-5bf1-9f80-967a59125bd6', name: 'Camagüey' },
  { provinceId: 'fb3e0561-f836-5ef5-9f25-5ef5008a06c3', name: 'Las Tunas' },
  { provinceId: 'a030d21a-e1dc-5698-abf3-8cd8dc4ca0d8', name: 'Holguín' },
  { provinceId: '71cc8d70-364f-5ecd-962f-fdb3d5fe1cc1', name: 'Granma' },
  { provinceId: '93f345fd-8daf-5db7-9d9f-a4ea35df05d3', name: 'Santiago de Cuba' },
  { provinceId: '80c12f19-cb5c-596f-8e5a-c62438e20cf0', name: 'Guantánamo' },
  { provinceId: 'fec118f4-3718-59ed-a030-3ec2b517156c', name: 'Isla de la Juventud' },
];

export const MUNICIPALITIES: MockMunicipality[] = [
  {
    municipalityId: '091faa83-28ee-5424-8cad-46167f879213',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Aguada de Pasajeros',
    hasCoverage: true,
  },
  {
    municipalityId: 'b59a2239-b0f4-5802-8c04-bdc37b4af8be',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Rodas',
    hasCoverage: true,
  },
  {
    municipalityId: 'b0ab4b86-25c7-5484-b47b-8a17c02c816d',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Lajas',
    hasCoverage: true,
  },
  {
    municipalityId: 'e39ff2dd-3cb9-584b-aa36-a90ca1574c0a',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Cruces',
    hasCoverage: true,
  },
  {
    municipalityId: 'b5e80fa3-0871-5516-b40a-2028fa7333ed',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Palmira',
    hasCoverage: true,
  },
  {
    municipalityId: '109e543b-b221-58bb-ae47-7aad265945bf',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Abreus',
    hasCoverage: true,
  },
  {
    municipalityId: '156923f5-cdcf-5fcd-9b63-8a2584ec3476',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Cumanayagua',
    hasCoverage: true,
  },
  {
    municipalityId: 'b6e4e008-484a-53b9-a3de-74a9c2bfedf5',
    provinceId: '092e3a1d-559e-5d57-a929-ee00f19aa3a4',
    name: 'Cienfuegos',
    hasCoverage: true,
  },
  {
    municipalityId: '6b19c55a-9d33-5adb-906e-71c7dfe469dd',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Trinidad',
    hasCoverage: true,
  },
  {
    municipalityId: '6a9e88c9-a99a-5abd-9907-013b1c1aec4c',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Boyeros',
    hasCoverage: true,
  },
];
