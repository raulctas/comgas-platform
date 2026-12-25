import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen } from '@testing-library/react';
import { I18nextProvider } from 'react-i18next';
import { createMemoryRouter, createRoutesFromElements, RouterProvider } from 'react-router-dom';

import { routes as paths } from 'constants/routes';
import { CONTRACTS } from 'data/contracts';
import { routes } from 'src/routes';

import { axe } from './axe';
import { createTestI18n, createTestQueryClient } from './test-utils';

/** Todas las páginas públicas, con su layout (cabecera y pie), como las ve el usuario. */
const PAGES: [string, string][] = [
  [paths.home, 'Gas licuado para tu hogar o tu negocio en Cuba'],
  [paths.products, 'Productos y servicios'],
  [paths.productDetail('recarga-10kg'), 'Recarga de 10 kg'],
  [paths.pickupPoints, 'Puntos de entrega'],
  [paths.howItWorks, 'Cómo funciona'],
  [paths.safety, 'Seguridad con los cilindros de gas'],
  [paths.aboutUs, 'Quiénes somos'],
  [paths.rights, 'Derechos y deberes'],
  [paths.faq, 'Preguntas frecuentes'],
  [paths.contact, 'Contacto'],
  [paths.complaints, 'Quejas y sugerencias'],
  ['/contract', 'Comprar gas'],
  [paths.buy, 'Comprar gas'],
  [paths.legal, 'Aviso legal'],
  [paths.privacy, 'Política de privacidad'],
  [paths.terms, 'Condiciones del servicio y de venta'],
  ['/no-existe', 'Página no encontrada'],
];

const renderRoute = (path: string) => {
  const router = createMemoryRouter(createRoutesFromElements(routes), {
    initialEntries: [path],
    future: { v7_relativeSplatPath: true },
  });
  return render(
    <QueryClientProvider client={createTestQueryClient()}>
      <I18nextProvider i18n={createTestI18n('es')}>
        <RouterProvider router={router} future={{ v7_startTransition: true }} />
      </I18nextProvider>
    </QueryClientProvider>,
  );
};

describe('accesibilidad de todas las páginas (vitest-axe)', () => {
  it.each(PAGES)('%s no tiene infracciones', async (path, title) => {
    const { container } = renderRoute(path);
    expect(
      await screen.findByRole('heading', { level: 1, name: title }, { timeout: 4000 }),
    ).toBeInTheDocument();

    expect(await axe(container)).toHaveNoViolations();
  });

  it('el primer contrato de ejemplo existe (lo usa la demostración de la compra)', () => {
    expect(CONTRACTS[0].contractNumber).toMatch(/^CG-/);
  });
});
