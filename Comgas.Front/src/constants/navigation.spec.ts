import es from '../../public/locales/es/translation.json';

import {
  FOOTER_LINKS,
  LEGAL_SECTION,
  MENU_SECTIONS,
  SEARCH_ENTRIES,
  SEARCH_SUGGESTIONS,
} from './navigation';

describe('navegación', () => {
  it('hay siete apartados en el menú', () => {
    expect(MENU_SECTIONS).toHaveLength(7);
  });

  it('cada apartado y cada enlace tienen texto y palabras clave del buscador', () => {
    [...MENU_SECTIONS, LEGAL_SECTION].forEach((section) => {
      expect(es.nav.sections, section.id).toHaveProperty(section.id);
    });
    [...SEARCH_ENTRIES, ...FOOTER_LINKS].forEach((item) => {
      expect(es.nav.items, item.id).toHaveProperty(item.id);
      expect(es.search.keywords, item.id).toHaveProperty(item.id);
    });
  });

  it('las sugerencias del buscador existen', () => {
    const ids = SEARCH_ENTRIES.map(({ id }) => id);
    expect(SEARCH_SUGGESTIONS.every((id) => ids.includes(id))).toBe(true);
  });
});
