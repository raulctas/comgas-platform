/** Los límites de la API. */
const MIN_PRICE = 0.01;
const MAX_PRICE = 10_000;

/**
 * Con coma o con punto, y dos decimales como máximo: «1.000» no vale, porque no se sabe si es uno o
 * mil. null si no es un precio válido.
 */
export const parsePrice = (text: string) => {
  const value = text.trim();
  if (!/^\d{1,5}([.,]\d{1,2})?$/.test(value)) {
    return null;
  }
  const price = Number(value.replace(',', '.'));
  return price >= MIN_PRICE && price <= MAX_PRICE ? price : null;
};
