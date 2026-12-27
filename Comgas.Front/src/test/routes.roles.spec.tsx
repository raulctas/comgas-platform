import { QueryClientProvider } from '@tanstack/react-query';
import { render, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { I18nextProvider } from 'react-i18next';
import { createMemoryRouter, createRoutesFromElements, RouterProvider } from 'react-router-dom';

import { routes as paths } from 'constants/routes';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { routes } from 'src/routes';

import { axe } from './axe';
import { createTestI18n, createTestQueryClient } from './test-utils';

const account = (role: string) => ({
  userId: 'u-1',
  email: 'perucho@comgas.example',
  fullName: 'Perucho Pérez',
  role,
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
  isEmailConfirmed: true,
});

const emptyPage = { pageIndex: 0, totalCount: 0, totalPages: 0, items: [] };

/** Monta la web entera en una ruta, con la sesión de ese rol (o sin sesión). */
const renderAs = (role: string | null, path: string) => {
  const original = apiClient.get.bind(apiClient);
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: object) => {
    if (url === '/accounts/me') {
      if (!role) throw new ApiError(401);
      return { data: account(role) };
    }
    if (/status-counts|sales-quotas/.test(url)) return { data: [] };
    return url === '/management/orders' || url === '/orders'
      ? { data: emptyPage }
      : original(url, config);
  });
  const router = createMemoryRouter(createRoutesFromElements(routes), {
    initialEntries: [path],
    future: { v7_relativeSplatPath: true },
  });
  const result = render(
    <QueryClientProvider client={createTestQueryClient()}>
      <I18nextProvider i18n={createTestI18n('es')}>
        <RouterProvider router={router} future={{ v7_startTransition: true }} />
      </I18nextProvider>
    </QueryClientProvider>,
  );
  return { ...result, router };
};

const heading = (name: string) =>
  screen.findByRole('heading', { level: 1, name }, { timeout: 4000 });

describe('qué ve cada rol', () => {
  afterEach(() => vi.restoreAllMocks());

  describe.each(['Manager', 'Administrator'])('%s', (role) => {
    it.each([paths.home, paths.products, paths.buy, paths.contact, paths.legal, '/no-existe'])(
      'en %s va a su inicio',
      async (path) => {
        const { router } = renderAs(role, path);

        expect(await heading('Hola, Perucho')).toBeInTheDocument();
        expect(router.state.location.pathname).toBe(paths.accountDashboard);
      },
    );

    it('solo tiene sus pedidos y sus datos, sin nada de la web pública', async () => {
      const user = userEvent.setup();
      const { container } = renderAs(role, paths.accountOrders);
      expect(await heading('Pedidos')).toBeInTheDocument();

      // En la cabecera, solo el logotipo y la cuenta: los apartados están en el menú de la cuenta.
      expect(within(screen.getByRole('banner')).getAllByRole('link')).toHaveLength(1);
      expect(screen.getByRole('link', { name: /Energy Comgas/ })).toHaveAttribute(
        'href',
        paths.accountDashboard,
      );
      expect(screen.queryByRole('link', { name: 'Comprar' })).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: 'Menú' })).not.toBeInTheDocument();
      expect(screen.queryByRole('button', { name: 'Buscar en la web' })).not.toBeInTheDocument();
      expect(await axe(container)).toHaveNoViolations();

      await user.click(screen.getByRole('button', { name: 'Menú de la cuenta de Perucho Pérez' }));
      await user.click(screen.getByRole('link', { name: 'Mis datos' }));
      expect(await heading('Mi cuenta')).toBeInTheDocument();
      expect(screen.getAllByText('perucho@comgas.example')[0]).toBeInTheDocument();
    });
  });

  it('la dirección entra en su inicio y no ve lo que no le toca', async () => {
    for (const path of [paths.home, paths.accountDashboard, paths.accountProducts]) {
      const { router, unmount } = renderAs('AdministrativeDirector', path);
      expect(await heading('Hola, Perucho')).toBeInTheDocument();
      expect(router.state.location.pathname).toBe(paths.accountDashboard);
      unmount();
      vi.restoreAllMocks();
    }

    const user = userEvent.setup();
    renderAs('AdministrativeDirector', paths.accountOrders);
    expect(await heading('Pedidos')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Menú de la cuenta de Perucho Pérez' }));
    const menu = within(screen.getByRole('dialog'));
    expect(menu.getByText('Gerencia comercial')).toBeInTheDocument();
    expect(menu.getAllByRole('link').map((link) => link.textContent)).toEqual([
      'Inicio',
      'Cupos de venta',
      'Ventas por punto',
      'Estadísticas de ventas',
      'Pedidos abiertos',
      'Historial de pedidos',
      'Clientes',
      'Quejas y sugerencias',
      'Mis datos',
    ]);
  });

  it('un cliente ve la web completa y, dentro de ella, sus pedidos', async () => {
    const { unmount } = renderAs('Customer', paths.products);
    expect(await heading('Productos')).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    renderAs('Customer', paths.myOrders);
    expect(await heading('Mis pedidos')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Menú' })).toBeInTheDocument();
  });

  it('sin sesión, los pedidos del gestor piden entrar', async () => {
    renderAs(null, paths.accountOrders);

    expect(await screen.findByRole('button', { name: 'Entrar' })).toBeInTheDocument();
  });
});
