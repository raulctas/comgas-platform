import type { Schemas } from 'libs/api/schemas';

/**
 * Compra en curso (Diseño de la web, Estado de la web): lo elegido, en sessionStorage para no
 * perderlo al recargar. Los datos del pagador nunca se guardan. Si el navegador no deja usar
 * sessionStorage, la compra sigue funcionando, solo que no sobrevive a una recarga.
 */
export interface StoredPurchase {
  lines: Record<string, number>;
  pickupPointId?: string;
  contactId?: string;
  /** Solo en la primera compra de un negocio. */
  business?: Schemas['BusinessInput'] | null;
  /** Empezada sin cuenta: al entrar sigue en quién recoge. */
  isGuest?: boolean;
}

const KEY = 'comgas.purchase';

export const loadPurchase = (): StoredPurchase | null => {
  try {
    const raw = sessionStorage.getItem(KEY);
    return raw ? (JSON.parse(raw) as StoredPurchase) : null;
  } catch {
    return null;
  }
};

export const savePurchase = (purchase: StoredPurchase | null) => {
  try {
    if (purchase) {
      sessionStorage.setItem(KEY, JSON.stringify(purchase));
    } else {
      sessionStorage.removeItem(KEY);
    }
  } catch {
    // Sin almacenamiento (modo privado estricto): no pasa nada.
  }
};
