import type { i18n } from 'i18next';
import { matchPath } from 'react-router-dom';

import { SEARCH_ENTRIES } from 'constants/navigation';
import { routes } from 'constants/routes';
import type { Product } from 'interfaces/catalog';
import { localized } from 'libs/format';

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

/**
 * Todas las entradas, ya traducidas al idioma activo. Los productos son los que se venden ahora;
 * mientras llegan, los de siempre.
 */
export const translatedEntries = (
  { t, language }: Pick<i18n, 't' | 'language'>,
  products?: Product[],
): (SearchResult & { haystack: string })[] => {
  const toEntry = (id: string, to: string, sectionId: string, name?: string) => {
    const title = name ?? t(`nav.items.${id}`);
    const section = t(`nav.sections.${sectionId}`);
    const keywords = t(`search.keywords.${id}`, { defaultValue: '' });
    return { id, to, title, section, haystack: normalize(`${title} ${section} ${keywords}`) };
  };

  const isProduct = (to: string) => matchPath(routes.productDetail(':slug'), to) !== null;
  const known = SEARCH_ENTRIES.filter(({ to }) => !products || !isProduct(to));
  const sold = (products ?? []).map(({ slug, name }) => {
    const to = routes.productDetail(slug);
    const id = SEARCH_ENTRIES.find((entry) => entry.to === to)?.id ?? slug;
    return toEntry(id, to, 'products', localized(name, language));
  });
  return [...sold, ...known.map(({ id, to, sectionId }) => toEntry(id, to, sectionId))];
};

/**
 * Busca en los contenidos de la web: una entrada aparece si contiene todas las
 * palabras escritas (en su título, su apartado o sus palabras clave).
 */
export const searchContent = (
  i18n: Pick<i18n, 't' | 'language'>,
  query: string,
  products?: Product[],
): SearchResult[] => {
  const words = normalize(query).split(/\s+/).filter(Boolean);
  if (words.length === 0) {
    return [];
  }
  return translatedEntries(i18n, products)
    .filter(({ haystack }) => words.every((word) => haystack.includes(word)))
    .slice(0, MAX_RESULTS)
    .map(({ id, to, title, section }) => ({ id, to, title, section }));
};
