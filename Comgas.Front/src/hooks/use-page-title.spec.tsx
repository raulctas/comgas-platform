import { act } from '@testing-library/react';

import { renderHookWithProviders, renderWithProviders } from 'test/test-utils';

import { usePageTitle } from './use-page-title';

const Page = ({ title }: { title?: string }) => {
  usePageTitle(title);
  return null;
};

describe('usePageTitle', () => {
  beforeEach(() => {
    document.head.innerHTML = '<meta name="description" content="">';
  });

  it('sin página pone el título general y la descripción en el idioma activo', async () => {
    const { i18n } = renderWithProviders(<Page />);
    expect(document.title).toBe('Energy Comgas · Gas licuado en Cuba');
    expect(document.querySelector('meta[name="description"]')).toHaveAttribute(
      'content',
      expect.stringContaining('gas licuado'),
    );

    await act(() => i18n.changeLanguage('en'));
    expect(document.title).toBe('Energy Comgas · LPG in Cuba');
  });

  it('con página pone «<página> · Energy Comgas»', () => {
    renderWithProviders(<Page title="Productos" />);

    expect(document.title).toBe('Productos · Energy Comgas');
  });
});

describe('usePageTitle con null', () => {
  it('no cambia el título', () => {
    document.title = 'Anterior';
    renderHookWithProviders(() => usePageTitle(null));

    expect(document.title).toBe('Anterior');
  });
});
