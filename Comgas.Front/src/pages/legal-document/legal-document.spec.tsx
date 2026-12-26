import { screen, within } from '@testing-library/react';
import { Route, Routes } from 'react-router-dom';

import { countPending } from 'components/legal-text';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import en from '../../../public/locales/en/translation.json';
import es from '../../../public/locales/es/translation.json';

import { LegalNotice, PrivacyPolicy, Terms } from './legal-document';

const renderAt = (route: string, language = 'es') =>
  renderWithProviders(
    <Routes>
      <Route path="/legal" element={<LegalNotice />} />
      <Route path="/privacy" element={<PrivacyPolicy />} />
      <Route path="/terms" element={<Terms />} />
    </Routes>,
    { route, language },
  );

/** Todos los textos de un documento, aplanados. */
const textsOf = (value: unknown): string[] =>
  typeof value === 'string' ? [value] : Object.values(value as object).flatMap(textsOf);

describe('textos legales', () => {
  it('el aviso legal se ve como borrador, con versión y huecos marcados', () => {
    const { container } = renderAt('/legal');

    expect(screen.getByRole('heading', { level: 1, name: 'Aviso legal' })).toBeInTheDocument();
    expect(screen.getByText('Borrador pendiente de revisión')).toBeInTheDocument();
    expect(screen.getByText('Versión 0.1 · fecha pendiente')).toBeInTheDocument();
    expect(screen.getByText('Dato pendiente: RNC')).toBeInTheDocument();
    expect(container.querySelectorAll('mark').length).toBeGreaterThan(5);
    expect(document.title).toBe('Aviso legal · Energy Comgas');
  });

  it('la privacidad tiene la tabla de datos y enlaza a los otros textos', () => {
    renderAt('/privacy');

    const table = screen.getByRole('table');
    expect(within(table).getAllByRole('columnheader')).toHaveLength(4);
    expect(within(table).getByRole('rowheader', { name: 'Pagador' })).toBeInTheDocument();
    const others = within(screen.getByRole('navigation', { name: 'Otros textos legales' }));
    expect(others.getAllByRole('link').map((link) => link.getAttribute('href'))).toEqual([
      '/legal',
      '/terms',
    ]);
  });

  it('las condiciones tienen sus dos partes y las obligaciones numeradas', () => {
    renderAt('/terms');

    expect(
      screen.getByRole('heading', { level: 2, name: 'Condiciones del contrato de servicio' }),
    ).toBeInTheDocument();
    expect(
      screen.getByRole('heading', { level: 2, name: 'Condiciones de venta' }),
    ).toBeInTheDocument();
    const obligations = screen
      .getByRole('heading', { name: 'Obligaciones del titular' })
      .closest('section')!;
    expect(within(obligations).getByRole('list').tagName).toBe('OL');
    expect(
      screen.getByText(/Puedes cancelar la compra en las 24 horas siguientes al pago/),
    ).toBeInTheDocument();
    expect(screen.getByText('Dato pendiente: plazo de pago')).toBeInTheDocument();
  });

  it('en inglés dice que prevalece la versión en español', () => {
    renderAt('/terms', 'en');

    expect(
      screen.getByRole('heading', { level: 1, name: 'Terms of service and sale' }),
    ).toBeInTheDocument();
    expect(screen.getByText(/the Spanish version prevails/)).toBeInTheDocument();
  });

  it.each(['legalPage', 'privacyPage', 'termsPage'] as const)(
    '%s tiene los mismos huecos pendientes en español y en inglés',
    (key) => {
      const pendingIn = (texts: string[]) => texts.map(countPending);
      expect(pendingIn(textsOf(en[key]))).toEqual(pendingIn(textsOf(es[key])));
    },
  );

  it('la única empresa que se nombra en la web es la dominicana', () => {
    for (const texts of [textsOf(es), textsOf(en)]) {
      expect(texts.filter((text) => /SURL|Punta Gorda/.test(text))).toEqual([]);
    }
  });

  it.each(['/legal', '/privacy', '/terms'])(
    '%s no tiene problemas de accesibilidad',
    async (route) => {
      const { container } = renderAt(route);

      expect(await axe(container)).toHaveNoViolations();
    },
  );
});
