import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useLocation } from 'react-router-dom';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { LanguageSelector } from './language-selector';

const CurrentSearch = () => <output data-testid="search">{useLocation().search}</output>;

describe('LanguageSelector', () => {
  it('marca el idioma activo', () => {
    renderWithProviders(<LanguageSelector />);

    expect(screen.getByRole('group', { name: 'Idioma de la web' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'ES, Español' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );
    expect(screen.getByRole('button', { name: 'EN, English' })).toHaveAttribute(
      'aria-pressed',
      'false',
    );
  });

  it('cambia la web al inglés', async () => {
    const { i18n } = renderWithProviders(<LanguageSelector />);

    await userEvent.click(screen.getByRole('button', { name: 'EN, English' }));

    expect(i18n.language).toBe('en');
    expect(screen.getByRole('group', { name: 'Website language' })).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'EN, English' })).toHaveAttribute(
      'aria-pressed',
      'true',
    );
  });

  it('quita ?lng= de la URL al elegir otro idioma', async () => {
    renderWithProviders(
      <>
        <LanguageSelector />
        <CurrentSearch />
      </>,
      { route: '/?lng=es&foo=1' },
    );

    await userEvent.click(screen.getByRole('button', { name: 'EN, English' }));

    expect(screen.getByTestId('search')).toHaveTextContent('?foo=1');
  });

  it('cada opción declara su idioma', () => {
    renderWithProviders(<LanguageSelector />);

    expect(screen.getByRole('button', { name: 'EN, English' })).toHaveAttribute('lang', 'en');
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<LanguageSelector tone="dark" />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
