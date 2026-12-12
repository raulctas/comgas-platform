export interface Language {
  code: string;
  label: string;
}

/**
 * Idiomas de la web: español (por defecto y de referencia) e inglés.
 * Para añadir uno: crear `public/locales/<code>/translation.json` y registrarlo aquí.
 */
export const SUPPORTED_LANGUAGES: Language[] = [
  { code: 'es', label: 'Español' },
  { code: 'en', label: 'English' },
];

export const DEFAULT_LANGUAGE = 'es';
