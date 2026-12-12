export interface Language {
  code: string;
  /** Nombre del idioma en su propio idioma (no se traduce). */
  label: string;
  /** Abreviatura que se ve en el selector. */
  shortLabel: string;
}

/**
 * Idiomas de la web: español (por defecto y de referencia) e inglés.
 * Para añadir uno: crear `public/locales/<code>/translation.json` y registrarlo aquí.
 */
export const SUPPORTED_LANGUAGES: Language[] = [
  { code: 'es', label: 'Español', shortLabel: 'ES' },
  { code: 'en', label: 'English', shortLabel: 'EN' },
];

export const DEFAULT_LANGUAGE = 'es';

/** Parámetro de la URL que fuerza el idioma (`?lng=en`). */
export const LANGUAGE_QUERY_PARAM = 'lng';
