import { createTestI18n } from 'test/test-utils';

import { normalize, searchContent } from './search-content';

describe('searchContent', () => {
  const { t } = createTestI18n('es');

  it('normaliza tildes, mayúsculas y espacios', () => {
    expect(normalize('  Módulo de INSTALACIÓN ')).toBe('modulo de instalacion');
  });

  it('sin texto no devuelve nada', () => {
    expect(searchContent(t, '   ')).toEqual([]);
  });

  it('busca en títulos, apartados y palabras clave, y exige todas las palabras', () => {
    expect(searchContent(t, 'fuga').map(({ id }) => id)).toEqual(['safety']);
    expect(searchContent(t, 'quejas').map(({ id }) => id)).toContain('complaints');
    expect(searchContent(t, 'recarga balon').map(({ id }) => id)).toEqual(['refill']);
  });

  it('busca en inglés con el idioma activo', () => {
    const { t: tEn } = createTestI18n('en');

    expect(searchContent(tEn, 'refill')[0]).toMatchObject({
      id: 'refill',
      title: 'Cylinder refill',
      to: '/products/recarga-10kg',
    });
  });
});
