import type { Product } from 'interfaces/catalog';
import { createTestI18n } from 'test/test-utils';

import { normalize, searchContent } from './search-content';

describe('searchContent', () => {
  const es = createTestI18n('es');

  it('normaliza tildes, mayúsculas y espacios', () => {
    expect(normalize('  Módulo de INSTALACIÓN ')).toBe('modulo de instalacion');
  });

  it('sin texto no devuelve nada', () => {
    expect(searchContent(es, '   ')).toEqual([]);
  });

  it('busca en títulos, apartados y palabras clave, y exige todas las palabras', () => {
    expect(searchContent(es, 'fuga').map(({ id }) => id)).toEqual(['safety']);
    expect(searchContent(es, 'quejas').map(({ id }) => id)).toContain('complaints');
    expect(searchContent(es, 'recarga balon').map(({ id }) => id)).toEqual(['refill']);
  });

  it('busca en inglés con el idioma activo', () => {
    const en = createTestI18n('en');

    expect(searchContent(en, 'refill')[0]).toMatchObject({
      id: 'refill',
      title: 'Cylinder refill',
      to: '/products/recarga-10kg',
    });
  });

  it('encuentra los productos nuevos y no los que ya no se venden', () => {
    const hose: Product = {
      id: 'p-9',
      slug: 'manguera',
      name: { es: 'Manguera', en: 'Hose' },
      description: { es: '', en: '' },
      type: 'installationModule',
      weightKilograms: null,
      price: { amount: 8, currency: 'USD' },
    };

    expect(searchContent(es, 'manguera', [hose])[0]).toMatchObject({
      title: 'Manguera',
      section: 'Productos',
      to: '/products/manguera',
    });
    expect(searchContent(es, 'recarga balon', [hose])).toEqual([]);
  });
});
