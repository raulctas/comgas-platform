import type { PickupPoint } from './catalog';

/** Un punto en el panel: lo que ve la web y lo que necesita el administrador. */
export interface ManagedPickupPoint extends PickupPoint {
  /** false: cerrado; no se ofrece en compras nuevas. */
  isActive: boolean;
  /** Pedidos sin terminar que se recogen aquí. */
  openOrders: number;
  rowVersion: number;
}

export interface ServedMunicipality {
  id: string;
  name: string;
  provinceName: string;
}
