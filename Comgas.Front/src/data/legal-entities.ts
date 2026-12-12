/**
 * Quién es quién en el pie (Definición general, Quién es quién). Provisional: en la
 * fase 2 estos datos llegan de la API (InvoiceIssuers), con sus datos fiscales.
 */
export const LEGAL_ENTITIES = {
  /** Vende y factura desde República Dominicana. */
  seller: { legalName: 'ENERGY & COMGAS SRL' },
  /** Entrega en sus puntos de Cuba. */
  deliveryProvider: { legalName: 'COMGAS SURL' },
} as const;
