import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { Managers } from 'pages/managers';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { Customers } from '.';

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

const contract = (contractNumber: string, ordersQuantity: number, openOrdersQuantity: number) => ({
  contractNumber,
  status: 'Active',
  municipalityName: 'Cruces',
  ordersQuantity,
  openOrdersQuantity,
});

const customers = [
  {
    customerId: 'c-1',
    hasAccount: true,
    isEmailConfirmed: true,
    fullName: 'Ana López',
    email: 'ana@example.com',
    phone: '+53 5 123 4567',
    contracts: [contract('CG-2026-000001-1', 3, 1), contract('CG-2026-000002-9', 2, 0)],
  },
  {
    customerId: 'c-2',
    hasAccount: true,
    isEmailConfirmed: false,
    fullName: 'Berta Gil',
    email: 'berta@example.com',
    phone: null,
    contracts: [],
  },
  {
    customerId: 'c-3',
    hasAccount: false,
    isEmailConfirmed: false,
    fullName: 'Carlos Ruiz',
    email: 'carlos@example.com',
    phone: '+5355000003',
    contracts: [{ ...contract('CG-2026-000003-7', 0, 0), status: 'Suspended' }],
  },
];

const staff = [
  {
    userId: 'm-1',
    email: 'perucho@comgas.example',
    fullName: 'Perucho Pérez',
    role: 'Manager',
    isActive: true,
    isInvitationPending: false,
    isTwoFactorEnabled: false,
    lastLoginAt: '2026-12-22T14:00:00Z',
  },
  {
    userId: 'm-2',
    email: 'nuevo@comgas.example',
    fullName: 'Nuevo Gestor',
    role: 'Manager',
    isActive: true,
    isInvitationPending: true,
    isTwoFactorEnabled: false,
    lastLoginAt: null,
  },
  {
    userId: 'm-3',
    email: 'antiguo@comgas.example',
    fullName: 'Antiguo Gestor',
    role: 'Manager',
    isActive: false,
    isInvitationPending: false,
    isTwoFactorEnabled: false,
    lastLoginAt: null,
  },
  {
    userId: 'a-1',
    email: 'admin@comgas.example',
    fullName: 'Una Administradora',
    role: 'Administrator',
    isActive: true,
    isInvitationPending: false,
    isTwoFactorEnabled: true,
    lastLoginAt: null,
  },
];

const mockApi = (role: string, respond: (url: string, config?: unknown) => unknown) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: unknown) => ({
    data: url === '/accounts/me' ? account(role) : respond(url, config),
  }));

const page = (items: unknown[], totalPages = 1) => ({
  pageIndex: 0,
  totalCount: items.length,
  totalPages,
  items,
});

const renderAt = (route: string) =>
  renderWithProviders(
    <Routes>
      <Route path="/account/customers" element={<Customers />} />
      <Route path="/account/managers" element={<Managers />} />
      <Route path="/account/dashboard" element={<p>Inicio del gestor</p>} />
    </Routes>,
    { route },
  );

afterEach(() => vi.restoreAllMocks());

describe('Customers', () => {
  it('muestra los datos, los contratos y los pedidos de cada cliente', async () => {
    mockApi('Manager', () => page(customers));
    const { container } = renderAt('/account/customers');

    expect(await screen.findByRole('heading', { name: 'Mis clientes' })).toBeInTheDocument();
    expect(await screen.findByText('3 clientes')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+53 5 123 4567' })).toHaveAttribute(
      'href',
      'tel:+5351234567',
    );
    expect(screen.getByRole('link', { name: '3 pedidos (1 abierto)' })).toHaveAttribute(
      'href',
      '/account/orders?search=CG-2026-000001-1',
    );
    // Sin pedidos abiertos, el enlace lleva al historial.
    expect(screen.getByRole('link', { name: '2 pedidos' })).toHaveAttribute(
      'href',
      '/account/orders?tab=history&search=CG-2026-000002-9',
    );

    const row = (name: string) => within(screen.getByText(name).closest('li') as HTMLElement);
    expect(row('Berta Gil').getByText('Sin contrato')).toBeInTheDocument();
    expect(row('Berta Gil').getByText('Correo sin confirmar')).toBeInTheDocument();
    expect(row('Carlos Ruiz').getByText('Sin cuenta en la web')).toBeInTheDocument();
    expect(row('Carlos Ruiz').queryByText('Correo sin confirmar')).not.toBeInTheDocument();
    expect(row('Carlos Ruiz').getByText(/Contrato no activo · Sin pedidos/)).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('el administrador los ve todos, busca y pasa de página', async () => {
    const user = userEvent.setup();
    const get = mockApi('Administrator', (_, config) =>
      (config as { params: { search?: string } }).params.search === 'nadie'
        ? page([])
        : page(customers, 2),
    );
    const lastParams = () => (get.mock.lastCall?.[1] as { params: object }).params;
    renderAt('/account/customers');

    expect(await screen.findByRole('heading', { name: 'Clientes' })).toBeInTheDocument();
    await user.click(await screen.findByRole('button', { name: 'Siguiente' }));
    expect(await screen.findByText('Página 2 de 2')).toBeInTheDocument();
    expect(lastParams()).toMatchObject({ pageIndex: 1 });

    await user.type(screen.getByRole('searchbox', { name: /Buscar por nombre/ }), ' nadie {Enter}');
    expect(await screen.findByText('No hay clientes con esa búsqueda.')).toBeInTheDocument();
    expect(lastParams()).toMatchObject({ search: 'nadie', pageIndex: 0 });
    await user.click(screen.getByRole('button', { name: 'Quitar la búsqueda' }));
    expect(await screen.findByText('Ana López')).toBeInTheDocument();
  });

  it('avisa si no se pueden cargar o si aún no hay ninguno', async () => {
    mockApi('Manager', () => {
      throw new ApiError(500);
    });
    const { unmount } = renderAt('/account/customers');
    expect(await screen.findByRole('alert')).toHaveTextContent('No se han podido cargar');
    unmount();
    vi.restoreAllMocks();

    mockApi('Manager', () => page([]));
    renderAt('/account/customers');
    expect(await screen.findByText('Todavía no hay clientes.')).toBeInTheDocument();
  });
});

describe('Managers', () => {
  it('el administrador ve los gestores, su estado y su último acceso', async () => {
    mockApi('Administrator', () => staff);
    const { container } = renderAt('/account/managers');

    expect(await screen.findByText('Perucho Pérez')).toBeInTheDocument();
    expect(screen.getAllByRole('listitem')).toHaveLength(3);
    expect(screen.queryByText('Una Administradora')).not.toBeInTheDocument();
    expect(screen.getByText('Activo')).toBeInTheDocument();
    expect(screen.getByText('Invitación pendiente')).toBeInTheDocument();
    expect(screen.getByText('De baja')).toBeInTheDocument();
    expect(screen.getByText(/Último acceso: 22 dic 2026/)).toBeInTheDocument();
    expect(screen.getAllByText('Todavía no ha entrado')).toHaveLength(2);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('avisa si no se pueden cargar o si no hay ninguno', async () => {
    mockApi('Administrator', () => {
      throw new ApiError(500);
    });
    const { unmount } = renderAt('/account/managers');
    expect(await screen.findByRole('alert')).toHaveTextContent('No se han podido cargar');
    unmount();
    vi.restoreAllMocks();

    mockApi('Administrator', () => []);
    renderAt('/account/managers');
    expect(await screen.findByText('Todavía no hay gestores.')).toBeInTheDocument();
  });

  it('un gestor no los ve: va a su inicio', async () => {
    const get = mockApi('Manager', () => staff);
    renderAt('/account/managers');

    expect(await screen.findByText('Inicio del gestor')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith('/management/staff-members');
  });
});
