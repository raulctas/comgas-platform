import type { TFunction } from 'i18next';

import { SEARCH_ENTRIES } from 'constants/navigation';

export interface SearchResult {
  id: string;
  to: string;
  title: string;
  section: string;
}

const MAX_RESULTS = 8;

/** Minúsculas y sin tildes, para que "recarga" encuentre "Recarga" y "modulo" encuentre "módulo". */
export const normalize = (text: string) =>
  text.normalize('NFD').replace(/[̀-ͯ]/g, '').toLowerCase().trim();

/** Todas las entradas, ya traducidas al idioma activo. */
export const translatedEntries = (t: TFunction): (SearchResult & { haystack: string })[] =>
  SEARCH_ENTRIES.map(({ id, to, sectionId }) => {
    const title = t(`nav.items.${id}`);
    const section = t(`nav.sections.${sectionId}`);
    const keywords = t(`search.keywords.${id}`, { defaultValue: '' });
    return { id, to, title, section, haystack: normalize(`${title} ${section} ${keywords}`) };
  });

/**
 * Busca en los contenidos de la web: una entrada aparece si contiene todas las
 * palabras escritas (en su título, su apartado o sus palabras clave).
 */
export const searchContent = (t: TFunction, query: string): SearchResult[] => {
  const words = normalize(query).split(/\s+/).filter(Boolean);
  if (words.length === 0) {
    return [];
  }
  return translatedEntries(t)
    .filter(({ haystack }) => words.every((word) => haystack.includes(word)))
    .slice(0, MAX_RESULTS)
    .map(({ id, to, title, section }) => ({ id, to, title, section }));
};
