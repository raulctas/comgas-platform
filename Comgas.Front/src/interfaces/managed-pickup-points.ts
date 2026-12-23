import type { PickupPoint } from './catalog';

/** Un punto en el panel: lo que ve la web y lo que necesita el administrador. */
export interface ManagedPickupPoint extends PickupPoint {
  /** false: cerrado; no se ofrece en compras nuevas. */
  isActive: boolean;
  /** false: el municipio no tiene servicio y el punto no sale en la web. */
  isMunicipalityActive: boolean;
  /** Pedidos sin terminar que se recogen aquí. */
  openOrders: number;
  rowVersion: number;
}

/** Un municipio en el panel, con o sin servicio. */
export interface ManagedMunicipality {
  id: string;
  name: string;
  provinceId: string;
  provinceName: string;
  /** Tiene servicio; para contratar hace falta además un punto abierto. */
  isActive: boolean;
  openPoints: number;
  contracts: number;
}
