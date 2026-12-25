/** Tipos de la web (ya transformados desde los DTO de la API). */

export interface Money {
  amount: number;
  /** Código ISO 4217, por ejemplo USD. */
  currency: string;
}

export type ProductType = 'newCylinder' | 'refill' | 'installationModule';

export interface Product {
  id: string;
  slug: string;
  type: ProductType;
  price: Money;
  /** Kilos de gas (null en los módulos). */
  weightKilograms: number | null;
}

export interface Province {
  id: string;
  name: string;
  hasCoverage: boolean;
}

export interface Municipality {
  id: string;
  name: string;
  hasCoverage: boolean;
  pickupPointsQuantity: number;
}

export type WeekDay =
  | 'monday'
  | 'tuesday'
  | 'wednesday'
  | 'thursday'
  | 'friday'
  | 'saturday'
  | 'sunday';

export interface OpeningHour {
  weekDay: WeekDay;
  /** Hora de Cuba, `HH:mm`. */
  opensAt: string;
  closesAt: string;
}

export interface PickupPoint {
  id: string;
  code: string;
  name: string;
  provinceName: string;
  municipalityName: string;
  address: string;
  directions: string | null;
  phone: string | null;
  location: { latitude: number; longitude: number } | null;
  /** Ordenado de lunes a domingo; un día que no aparece está cerrado. */
  openingHours: OpeningHour[];
  productIds: string[];
  /** Dirección, horario o teléfono pendientes de confirmar. */
  isProvisional: boolean;
}

/** Un servicio que el cliente puede comprar ahora, con su máximo. */
export interface PurchaseOption {
  productId: string;
  slug: string;
  type: ProductType;
  price: Money;
  /** 0 si ahora no puede comprarlo. */
  maxQuantity: number;
}

/** Lo que puede comprar el cliente. */
export interface PurchaseOptions {
  /** false hasta la primera compra: solo entonces se puede decir que es para un negocio. */
  hasBought: boolean;
  /** Los de la última compra; el punto puede haberse cerrado y el contacto, borrado. */
  suggestedPickupPointId: string | null;
  suggestedContactId: string | null;
  heldCylinders: number;
  options: PurchaseOption[];
  /** Si en este entorno se puede pagar en línea. */
  isPaymentAvailable: boolean;
}
