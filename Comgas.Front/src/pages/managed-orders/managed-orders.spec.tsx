import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { ManagedOrder } from './managed-order';
import { ManagedOrders } from './managed-orders';

const manager = {
  userId: 'u-1',
  email: 'perucho@comgas.example',
  fullName: 'Perucho',
  role: 'Manager',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

const summary = (code: string, status: string, holder: string) => ({
  reservationCode: code,
  status,
  createdAt: '2026-12-20T18:05:00Z',
  paidAt: null,
  pickupAvailableFrom: null,
  contractNumber: 'CG-2026-000123-4',
  segment: 'Family',
  holderFullName: holder,
  holderPhone: '+53 5 123 4567',
  pickupPointName: 'COMGAS Cruces',
  productsSummary: '1 × Cilindro nuevo con 10 kg de GLP',
  total: { amount: 105, currencyId: 'USD' },
  isNotCollected: false,
  rowVersion: 1,
});

const page = (items: unknown[], totalPages = 1) => ({
  pageIndex: 0,
  totalCount: items.length,
  totalPages,
  items,
});

const detail = {
  reservationCode: 'ABCDEFGHJK',
  status: 'Placed',
  createdAt: '2026-12-20T18:05:00Z',
  paidAt: null,
  pickupAvailableFrom: null,
  isNotCollected: true,
  deliveredAt: null,
  cancelledAt: null,
  contract: {
    contractNumber: 'CG-2026-000123-4',
    holderMaskedName: 'M. Pérez G.',
    municipalityName: 'Cruces',
    provinceName: 'Cienfuegos',
  },
  pickupPoint: {
    pickupPointId: 'p-1',
    code: 'CRU',
    name: 'COMGAS Cruces',
    municipalityName: 'Cruces',
    provinceName: 'Cienfuegos',
    address: 'Calle Martí 12',
    openingHours: [],
    availableProductIds: [],
    isProvisional: false,
  },
  hasPickupCode: false,
  payer: { fullName: 'Ana Payer', emailMasked: 'a***@example.com' },
  lines: [
    {
      productId: 'x',
      slug: 'cilindro-nuevo-10kg',
      type: 'NewCylinderWithGas',
      unitPrice: { amount: 105, currencyId: 'USD' },
      itemsQuantity: 1,
      lineTotal: { amount: 105, currencyId: 'USD' },
    },
  ],
  subtotal: { amount: 105, currencyId: 'USD' },
  total: { amount: 105, currencyId: 'USD' },
  expectedReturnedCylindersQuantity: 0,
  timeline: [
    { occurredAt: '2026-12-20T18:05:00Z', type: 'StatusChanged', status: 'Placed', note: null },
    { occurredAt: '2026-12-20T19:00:00Z', type: 'Note', status: null, note: 'Llamado' },
  ],
  canRetryPayment: true,
  contractId: 'c-1',
  holder: {
    holderFullName: 'María Pérez García',
    nationalId: '85010112345',
    phone: '+53 5 123 4567',
    email: 'maria@example.com',
    address: 'Calle 1 # 23',
  },
  fullPayer: {
    fullName: 'Ana Payer',
    email: 'ana@example.com',
    phone: null,
    countryId: 'ES',
    customerUserId: null,
  },
  pickupPerson: { fullName: 'Luis Gómez Pérez', nationalIdMasked: '*******6789', isHolder: false },
  fullPickupPerson: { fullName: 'Luis Gómez Pérez', nationalId: '90020212345', isHolder: false },
  rowVersion: 1,
};

/** Responde /accounts/me con el usuario y el resto con lo que diga el test. */
const mockApi = (user: unknown, respond: (url: string, config?: unknown) => unknown) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: unknown) => {
    if (url === '/accounts/me') {
      if (!user) throw new ApiError(401);
      return { data: user };
    }
    return { data: await respond(url, config) };
  });

const renderAt = (route: string) =>
  renderWithProviders(
    <Routes>
      <Route path="/account/orders" element={<ManagedOrders />} />
      <Route path="/account/orders/:reservationCode" element={<ManagedOrder />} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
      <Route path="/login" element={<h1>Acceder</h1>} />
    </Routes>,
    { route },
  );

describe('ManagedOrders', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra los pedidos abiertos, los más recientes primero, y cambia al historial', async () => {
    const user = userEvent.setup();
    const get = mockApi(manager, (_url, config) => {
      const { statuses } = (config as { params: { statuses: string[] } }).params;
      return statuses.includes('Placed')
        ? page([summary('ABCDEFGHJK', 'Placed', 'María Pérez García')])
        : page([]);
    });
    renderAt('/account/orders');

    expect(await screen.findByRole('heading', { name: 'Pedidos' })).toBeInTheDocument();
    expect(screen.getByRole('tab', { name: 'Pedidos abiertos' })).toHaveAttribute(
      'aria-selected',
      'true',
    );
    const row = await screen.findByRole('link', { name: /María Pérez García/ });
    expect(row).toHaveAttribute('href', '/account/orders/ABCDEFGHJK');
    expect(within(row).getByText('Pendiente de pago')).toBeInTheDocument();
    expect(screen.getByText('1 pedido')).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith(
      '/management/orders',
      expect.objectContaining({
        params: expect.objectContaining({
          statuses: ['Placed', 'Paid', 'InWarehouse', 'ReadyForPickup', 'Incident'],
          sortBy: 'CreatedAt',
          sortDirection: 'Desc',
          pageIndex: 0,
        }),
      }),
    );

    await user.click(screen.getByRole('tab', { name: 'Historial de pedidos' }));

    expect(await screen.findByText('Todavía no hay pedidos terminados.')).toBeInTheDocument();
    expect(get).toHaveBeenLastCalledWith(
      '/management/orders',
      expect.objectContaining({
        params: expect.objectContaining({ statuses: ['Delivered', 'Cancelled', 'Refunded'] }),
      }),
    );
  });

  it('pasa de página', async () => {
    const user = userEvent.setup();
    const get = mockApi(manager, () =>
      page([summary('ABCDEFGHJK', 'Delivered', 'María Pérez García')], 3),
    );
    renderAt('/account/orders?tab=history&page=1');

    expect(await screen.findByText('Página 2 de 3')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Siguiente' }));
    expect(await screen.findByText('Página 3 de 3')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Siguiente' })).toBeDisabled();
    await user.click(screen.getByRole('button', { name: 'Anterior' }));
    await user.click(await screen.findByRole('button', { name: 'Anterior' }));
    expect(await screen.findByText('Página 1 de 3')).toBeInTheDocument();
    expect(get).toHaveBeenLastCalledWith(
      '/management/orders',
      expect.objectContaining({ params: expect.objectContaining({ pageIndex: 0 }) }),
    );
  });

  it('busca y filtra por estado, y quita los filtros', async () => {
    const user = userEvent.setup();
    const get = mockApi(manager, () => page([]));
    renderAt('/account/orders?page=2');
    const lastParams = () => (get.mock.lastCall?.[1] as { params: Record<string, unknown> }).params;

    await user.type(await screen.findByRole('searchbox', { name: /Buscar por código/ }), ' María ');
    await user.click(screen.getByRole('button', { name: 'Buscar' }));
    expect(await screen.findByText('No hay pedidos con esos filtros.')).toBeInTheDocument();
    expect(lastParams()).toMatchObject({ search: 'María', pageIndex: 0 });

    await user.selectOptions(screen.getByRole('combobox', { name: 'Estado' }), 'En almacén');
    await waitFor(() =>
      expect(lastParams()).toMatchObject({ search: 'María', statuses: ['InWarehouse'] }),
    );
    await user.selectOptions(screen.getByRole('combobox', { name: 'Estado' }), 'Sin recoger');
    await waitFor(() =>
      expect(lastParams()).toMatchObject({ statuses: ['ReadyForPickup'], isNotCollected: true }),
    );

    // Al cambiar de pestaña se conserva la búsqueda, pero no el estado.
    await user.click(screen.getByRole('tab', { name: 'Historial de pedidos' }));
    await waitFor(() =>
      expect(lastParams()).toMatchObject({
        search: 'María',
        statuses: ['Delivered', 'Cancelled', 'Refunded'],
      }),
    );
    expect(screen.getByRole('combobox', { name: 'Estado' })).toHaveValue('');

    await user.click(await screen.findByRole('button', { name: 'Quitar los filtros' }));
    expect(await screen.findByText('Todavía no hay pedidos terminados.')).toBeInTheDocument();
    expect(screen.getByRole('searchbox', { name: /Buscar por código/ })).toHaveValue('');
  });

  it('muestra el teléfono, el punto y desde cuándo se recoge, y marca los que nadie ha recogido', async () => {
    const late = {
      pickupAvailableFrom: '2026-12-21T14:00:00Z',
      isNotCollected: true,
    };
    mockApi(manager, () =>
      page([
        { ...summary('ABCDEFGHJK', 'ReadyForPickup', 'María Pérez García'), ...late },
        { ...summary('KJHGFEDCBA', 'Delivered', 'Rosa Gómez Pérez'), ...late },
      ]),
    );
    renderAt('/account/orders');

    const waiting = within(await screen.findByRole('link', { name: /María Pérez García/ }));
    expect(waiting.getByText('+53 5 123 4567 · COMGAS Cruces')).toBeInTheDocument();
    expect(waiting.getByText(/Se puede recoger desde el 21 dic 2026/)).toBeInTheDocument();
    expect(waiting.getByText('Sin recoger')).toBeInTheDocument();
    const delivered = within(screen.getByRole('link', { name: /Rosa Gómez Pérez/ }));
    expect(delivered.queryByText('Sin recoger')).not.toBeInTheDocument();
  });

  it('avisa si no se pueden cargar', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/accounts/me') return { data: manager };
      throw new ApiError(500);
    });
    renderAt('/account/orders');

    expect(await screen.findByRole('alert')).toHaveTextContent('No se han podido cargar');
  });

  it('sin sesión va al acceso y un cliente va a Mi cuenta', async () => {
    mockApi(null, () => page([]));
    const { unmount } = renderAt('/account/orders');
    expect(await screen.findByRole('heading', { name: 'Acceder' })).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    mockApi({ ...manager, role: 'Customer' }, () => page([]));
    renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
  });

  it('el listado no tiene problemas de accesibilidad', async () => {
    mockApi(manager, () => page([summary('ABCDEFGHJK', 'ReadyForPickup', 'María Pérez García')]));
    const { container } = renderAt('/account/orders');

    await screen.findByRole('link', { name: /María Pérez García/ });
    expect(await axe(container)).toHaveNoViolations();
  });
});

describe('ManagedOrder', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra la ficha completa del pedido', async () => {
    const get = mockApi(manager, () => detail);
    const { container } = renderAt('/account/orders/ABCDEFGHJK');

    expect(await screen.findByRole('heading', { name: 'Pedido ABCDEFGHJK' })).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith('/management/orders/ABCDEFGHJK');
    expect(screen.getByText('85010112345')).toBeInTheDocument();
    expect(screen.getByText('Calle 1 # 23, Cruces (Cienfuegos)')).toBeInTheDocument();
    expect(screen.getByText('ana@example.com')).toBeInTheDocument();
    expect(screen.getByText('España')).toBeInTheDocument();
    expect(screen.getByText('Luis Gómez Pérez')).toBeInTheDocument();
    expect(screen.getByText('90020212345')).toBeInTheDocument();
    expect(screen.getByText('Una persona autorizada')).toBeInTheDocument();
    expect(screen.getByText('Sí, más de 72 horas')).toBeInTheDocument();
    expect(screen.getByText('COMGAS Cruces')).toBeInTheDocument();
    expect(screen.getByRole('cell', { name: 'Cilindro nuevo con gas' })).toBeInTheDocument();
    expect(screen.getByText(/Novedad — Llamado/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Volver a los pedidos' })).toHaveAttribute(
      'href',
      '/account/orders',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('avisa si el pedido no existe', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/accounts/me') return { data: manager };
      throw new ApiError(404);
    });
    renderAt('/account/orders/ZZZZZZZZZZ');

    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos encontrado ese pedido.');
  });
});
