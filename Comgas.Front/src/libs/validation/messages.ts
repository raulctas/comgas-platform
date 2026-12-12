import type { TFunction } from 'i18next';

/**
 * Los esquemas zod no traducen: guardan en el mensaje la clave de `validation.*` y
 * sus valores, y la web lo traduce al mostrarlo. Así el mismo esquema sirve en
 * español y en inglés, y cambia de idioma sin volver a validar.
 */
export const message = (key: string, values?: Record<string, unknown>) =>
  JSON.stringify({ key: `validation.${key}`, values });

/** Traduce el mensaje de error de un campo (de un esquema o ya traducido por la API). */
export const translateError = (t: TFunction, error?: { message?: string }) => {
  if (!error?.message) {
    return undefined;
  }
  try {
    const { key, values } = JSON.parse(error.message) as {
      key: string;
      values?: Record<string, unknown>;
    };
    return t(key, values);
  } catch {
    return error.message;
  }
};
