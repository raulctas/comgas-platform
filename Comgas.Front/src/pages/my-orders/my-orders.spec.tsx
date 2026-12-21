import { screen } from '@testing-library/react';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { MyOrder } from './my-order';
import { MyOrders } from './my-orders';

const customer = {
  userId: 'u-9',
  email: 'cliente@example.com',
  fullName: 'Lucía Rodríguez',
  role: 'Customer',
  isEmailConfirmed: true,
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

const summary = (code: string, status: string) => ({
  reservationCode: code,
  createdAt: '2026-12-20T18:05:00Z',
  status,
  contractNumber: 'CG-2027-000102-5',
  municipalityName: 'Cruces',
  total: { amount: 15, currencyId: 'USD' },
  itemsQuantity: 2,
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
  isNotCollected: false,
  deliveredAt: null,
  cancelledAt: null,
  contract: {
    contractNumber: 'CG-2027-000102-5',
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
  payer: { fullName: 'Lucía Rodríguez', emailMasked: 'c***@example.com' },
  pickupPerson: { fullName: 'M. Pérez G.', nationalIdMasked: '*******2345', isHolder: true },
  lines: [
    {
      productId: 'x',
      slug: 'recarga-10kg',
      type: 'Refill',
      unitPrice: { amount: 7.5, currencyId: 'USD' },
      itemsQuantity: 2,
      lineTotal: { amount: 15, currencyId: 'USD' },
    },
  ],
  subtotal: { amount: 15, currencyId: 'USD' },
  total: { amount: 15, currencyId: 'USD' },
  expectedReturnedCylindersQuantity: 2,
  timeline: [
    { occurredAt: '2026-12-20T18:05:00Z', type: 'StatusChanged', status: 'Placed', note: null },
  ],
  canRetryPayment: false,
};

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
      <Route path="/account/my-orders" element={<MyOrders />} />
      <Route path="/account/my-orders/:reservationCode" element={<MyOrder />} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
      <Route path="/login" element={<h1>Acceder</h1>} />
    </Routes>,
    { route },
  );

describe('MyOrders', () => {
  afterEach(() => vi.restoreAllMocks());

  it('lista los pedidos de la cuenta, los más recientes primero, con enlace a su ficha', async () => {
    const get = mockApi(customer, () => page([summary('ABCDEFGHJK', 'Placed')]));
    const { container } = renderAt('/account/my-orders');

    const row = await screen.findByRole('link', { name: /ABCDEFGHJK/ });
    expect(row).toHaveAttribute('href', '/account/my-orders/ABCDEFGHJK');
    expect(row).toHaveTextContent('CG-2027-000102-5 · Cruces');
    expect(row).toHaveTextContent('2 artículos');
    expect(row).toHaveTextContent('Pendiente de pago');
    expect(get).toHaveBeenCalledWith('/orders', { params: { pageIndex: 0, pageSize: 20 } });
    expect(await axe(container)).toHaveNoViolations();
  });

  it('sin pedidos invita a comprar', async () => {
    mockApi(customer, () => page([]));
    renderAt('/account/my-orders');

    expect(await screen.findByText('Todavía no has hecho ningún pedido.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Hacer un pedido' })).toHaveAttribute('href', '/buy');
  });

  it('solo para clientes: sin sesión, al acceso; un gestor, a Mi cuenta', async () => {
    mockApi(null, () => page([]));
    const { unmount } = renderAt('/account/my-orders');
    expect(await screen.findByRole('heading', { name: 'Acceder' })).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    mockApi({ ...customer, role: 'Manager' }, () => page([]));
    renderAt('/account/my-orders');
    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
  });
});

describe('MyOrder', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra el pedido con quién recoge y sin datos completos del titular', async () => {
    const get = mockApi(customer, () => detail);
    const { container } = renderAt('/account/my-orders/ABCDEFGHJK');

    expect(await screen.findByRole('heading', { name: 'Pedido ABCDEFGHJK' })).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith('/orders/ABCDEFGHJK');
    expect(screen.getByText('*******2345')).toBeInTheDocument();
    expect(screen.getByText('El titular del contrato')).toBeInTheDocument();
    expect(screen.getByText('COMGAS Cruces')).toBeInTheDocument();
    expect(screen.getByRole('cell', { name: 'Recarga de 10 kg' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Volver a mis pedidos' })).toHaveAttribute(
      'href',
      '/account/my-orders',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('avisa si el pedido no es de la cuenta', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/accounts/me') return { data: customer };
      throw new ApiError(404);
    });
    renderAt('/account/my-orders/ZZZZZZZZZZ');

    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos encontrado ese pedido.');
  });
});
