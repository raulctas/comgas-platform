/**
 * Nombre visible de la marca (docs/diseno.md). Los datos
 * fiscales de ENERGY & COMGAS SRL no van aquí: los dará la API desde
 * el emisor de facturas.
 */
export const COMPANY = {
  brandName: 'Energy Comgas',
  /** Buzón de atención al cliente: dudas, quejas y sugerencias. */
  contactEmail: 'info@energycomgas.com',
  /** Teléfono de guardia, las 24 horas: averías y fugas. También está escrito en la guía de seguridad (safetyPage). */
  guardPhone: '+53 5 341 6335',
} as const;
