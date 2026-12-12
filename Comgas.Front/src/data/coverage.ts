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
  // Con puntos de entrega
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
  // Sin puntos de entrega todavía (de las provincias con cobertura)
  {
    municipalityId: '446bc38a-0c79-579d-9831-ec930744dbb2',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Yaguajay',
    hasCoverage: false,
  },
  {
    municipalityId: '02d4f1df-ec88-5357-a903-0da2a880048d',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Jatibonico',
    hasCoverage: false,
  },
  {
    municipalityId: '509b9042-1437-5519-8f42-d49ed06b581f',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Taguasco',
    hasCoverage: false,
  },
  {
    municipalityId: '6b35164c-56c8-5d04-beec-f269b7b81d1c',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Cabaiguán',
    hasCoverage: false,
  },
  {
    municipalityId: '875cfbe9-a09f-58af-bce9-c5e6fbdfcb20',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Fomento',
    hasCoverage: false,
  },
  {
    municipalityId: '5c606065-d7a6-5f01-8fed-34b1f75b6427',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'Sancti Spíritus',
    hasCoverage: false,
  },
  {
    municipalityId: '5e6cc207-6385-53e7-b24a-a97d1bb3b93f',
    provinceId: 'b190ee61-0e44-5f44-9aa5-cc904f0cc379',
    name: 'La Sierpe',
    hasCoverage: false,
  },
  {
    municipalityId: 'd3291769-5303-58e2-8f5f-556f992788df',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Playa',
    hasCoverage: false,
  },
  {
    municipalityId: '91f0e831-33ea-5b20-946e-4d33d419553e',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Plaza de la Revolución',
    hasCoverage: false,
  },
  {
    municipalityId: 'a5505db1-3056-51cc-994e-66ffdb1a8e3e',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Centro Habana',
    hasCoverage: false,
  },
  {
    municipalityId: '222d2a0c-f384-5f9b-95d3-999d4720a290',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'La Habana Vieja',
    hasCoverage: false,
  },
  {
    municipalityId: '389982e1-1b28-5b55-967a-9dbcff9eb4b2',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Regla',
    hasCoverage: false,
  },
  {
    municipalityId: '7b0edc16-278b-5c90-b8d9-a8a6774fef0e',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'La Habana del Este',
    hasCoverage: false,
  },
  {
    municipalityId: 'e5f12360-9553-576b-9dad-ff661c950b86',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Guanabacoa',
    hasCoverage: false,
  },
  {
    municipalityId: 'f662fbc2-b61e-5266-b0c4-0a362e0dc644',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'San Miguel del Padrón',
    hasCoverage: false,
  },
  {
    municipalityId: '2c8e3ee8-6138-5b7a-9a93-3d3b34d937f4',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Diez de Octubre',
    hasCoverage: false,
  },
  {
    municipalityId: '559b4595-9a8e-5ea8-87f7-52fba9fea5f3',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Cerro',
    hasCoverage: false,
  },
  {
    municipalityId: '5b4b064f-4019-55e9-a9a8-6427eb57f76d',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Marianao',
    hasCoverage: false,
  },
  {
    municipalityId: '20183e0f-2447-5679-9fc1-f1c8fd432b29',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'La Lisa',
    hasCoverage: false,
  },
  {
    municipalityId: '3f4b4135-a2ca-5a98-9787-586f2ada645b',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Arroyo Naranjo',
    hasCoverage: false,
  },
  {
    municipalityId: '3bd6f3e3-656c-511c-ac93-4b433ab903e6',
    provinceId: '4f26c842-26da-5dd6-95f4-b0db3670384a',
    name: 'Cotorro',
    hasCoverage: false,
  },
];
