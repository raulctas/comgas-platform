import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { DEMO_CUSTOMER_CONTRACTS } from 'data/demo-customer';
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
  refunded: { amount: 0, currencyId: 'USD' },
  refundable: { amount: 0, currencyId: 'USD' },
  paymentDueAt: null,
};

const mockApi = (user: unknown, respond: (url: string, config?: unknown) => unknown) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: unknown) => {
    if (url === '/accounts/me') {
      if (!user) throw new ApiError(401);
      return { data: user };
    }
    if (url === '/accounts/me/contracts') return { data: DEMO_CUSTOMER_CONTRACTS };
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
    expect(row).toHaveTextContent('Yamila Rodríguez López · Cruces');
    expect(row).not.toHaveTextContent('CG-2027');
    expect(row).toHaveTextContent('2 artículos');
    expect(row).toHaveTextContent('Pendiente de pago');
    expect(get).toHaveBeenCalledWith('/orders', { params: { pageIndex: 0, pageSize: 20 } });
    expect(await axe(container)).toHaveNoViolations();
  });

  it('un pedido entregado se puede repetir desde la lista', async () => {
    mockApi(customer, () => page([summary('ABCDEFGHJK', 'Delivered'), summary('BBB', 'Paid')]));
    renderAt('/account/my-orders');

    const links = await screen.findAllByRole('link', { name: /Repetir pedido/ });
    expect(links).toHaveLength(1);
    expect(links[0]).toHaveAttribute('href', '/buy?repeat=ABCDEFGHJK');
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
    expect(screen.getByText('M. Pérez G. (*******2345)')).toBeInTheDocument();
    expect(screen.getByText('Falta pagarlo')).toBeInTheDocument();
    expect(screen.getByText(/2 cilindros vacíos/)).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /Repetir pedido/ })).not.toBeInTheDocument();
    expect(screen.getByText('COMGAS Cruces')).toBeInTheDocument();
    expect(screen.getByRole('cell', { name: 'Recarga de 10 kg' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Volver a mis pedidos' })).toHaveAttribute(
      'href',
      '/account/my-orders',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it.each([
    [{ status: 'Paid' }, 'Lo estamos preparando', 'Pagado'],
    [
      { status: 'InWarehouse', pickupAvailableFrom: '2026-12-21T13:00:00Z' },
      /No será antes del/,
      'En almacén',
    ],
    [{ status: 'ReadyForPickup' }, 'Ya puedes recogerlo', 'Listo para recoger'],
    [
      { status: 'ReadyForPickup', pickupAvailableFrom: '2999-01-01T13:00:00Z' },
      /COMGAS Cruces a partir del/,
      'Listo para recoger',
    ],
    [
      { status: 'ReadyForPickup', isNotCollected: true },
      'Tu pedido te está esperando',
      'Listo para recoger',
    ],
    [{ status: 'Delivered', deliveredAt: '2026-12-22T13:00:00Z' }, 'Pedido entregado', 'Entregado'],
    [{ status: 'Incident' }, 'Hay una incidencia con tu pedido', null],
    [{ status: 'Cancelled', pickupPoint: null }, 'Pedido cancelado', null],
    [
      { status: 'Cancelled', refundable: { amount: 105, currencyId: 'USD' } },
      'Vamos a devolver 105 US$ al medio con el que se pagó. Te avisaremos cuando esté hecho.',
      null,
    ],
    [{ status: 'Refunded' }, 'Pedido reembolsado', null],
  ])('dice qué toca hacer: %o', async (changes, text, currentStep) => {
    mockApi(customer, () => ({ ...detail, ...changes }));
    const { container } = renderAt('/account/my-orders/ABCDEFGHJK');

    expect(await screen.findByText(text)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Repetir pedido/ })).toHaveAttribute(
      'href',
      '/buy?repeat=ABCDEFGHJK',
    );
    const progress = screen.queryByRole('list', { name: 'Camino del pedido' });
    if (currentStep) {
      expect(progress?.querySelector('[aria-current="step"]')).toHaveTextContent(currentStep);
    } else {
      expect(progress).not.toBeInTheDocument();
    }
    expect(await axe(container)).toHaveNoViolations();
  });

  it('dice cuánto se ha devuelto', async () => {
    mockApi(customer, () => ({
      ...detail,
      status: 'Refunded',
      refunded: { amount: 105, currencyId: 'USD' },
    }));
    renderAt('/account/my-orders/ABCDEFGHJK');
    expect(await screen.findByText('Devuelto')).toBeInTheDocument();
  });

  it('dice quién tiene que ir si no recoge el titular, y no pide cilindros si no hay recargas', async () => {
    mockApi(customer, () => ({
      ...detail,
      expectedReturnedCylindersQuantity: 0,
      pickupPerson: { fullName: 'Pedro Gil', nationalIdMasked: '*******1111', isHolder: false },
    }));
    renderAt('/account/my-orders/ABCDEFGHJK');

    expect(await screen.findByText(/carné de identidad de Pedro Gil/)).toBeInTheDocument();
    expect(screen.queryByText(/cilindros? vacío/)).not.toBeInTheDocument();
  });

  it('un pedido pagado enseña su QR de recogida y el código por si no se lee', async () => {
    const get = mockApi(customer, (url) =>
      url.endsWith('/pickup-code')
        ? { qrSvg: '<svg viewBox="0 0 1 1"/>', verificationCode: 'ABC234' }
        : { ...detail, status: 'Paid', hasPickupCode: true },
    );
    const { container } = renderAt('/account/my-orders/ABCDEFGHJK');

    const qr = await screen.findByRole('img', {
      name: 'Código QR para recoger el pedido ABCDEFGHJK',
    });
    expect(qr).toHaveAttribute(
      'src',
      `data:image/svg+xml,${encodeURIComponent('<svg viewBox="0 0 1 1"/>')}`,
    );
    expect(screen.getByText('ABC234')).toBeInTheDocument();
    expect(screen.getByText(/El código QR de este pedido/)).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith('/orders/ABCDEFGHJK/pickup-code');
    expect(await axe(container)).toHaveNoViolations();
  });

  it('avisa si no se puede cargar el QR', async () => {
    mockApi(customer, (url) => {
      if (url.endsWith('/pickup-code')) throw new ApiError(404);
      return { ...detail, status: 'Paid', hasPickupCode: true };
    });
    renderAt('/account/my-orders/ABCDEFGHJK');

    expect(await screen.findByText(/No hemos podido cargar tu código/)).toBeInTheDocument();
  });

  it('avisa si el pedido no es de la cuenta', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/accounts/me') return { data: customer };
      throw new ApiError(404);
    });
    renderAt('/account/my-orders/ZZZZZZZZZZ');

    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos encontrado ese pedido.');
  });

  it('un pedido sin pagar se puede pagar, y un pago rechazado se reintenta', async () => {
    mockApi(customer, () => ({ ...detail, canRetryPayment: true }));
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(409))
      .mockResolvedValue({ data: { url: '/account' } });
    renderAt('/account/my-orders/ABCDEFGHJK?payment=failed');

    expect(await screen.findByText('El pago no se completó')).toBeInTheDocument();
    expect(screen.queryByText('Falta pagarlo')).not.toBeInTheDocument();
    const user = userEvent.setup();
    await user.click(screen.getByRole('button', { name: /Pagar 15/ }));
    expect(await screen.findByText(/No hemos podido abrir la página de pago/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /Pagar 15/ }));

    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/orders/ABCDEFGHJK/payments');
  });

  it('una pasarela de verdad se abre en su propia dirección', async () => {
    mockApi(customer, () => ({
      ...detail,
      canRetryPayment: true,
      paymentDueAt: '2026-12-21T18:05:00Z',
    }));
    vi.spyOn(apiClient, 'post').mockResolvedValue({ data: { url: 'https://pasarela.example/1' } });
    const assign = vi.fn();
    vi.stubGlobal('location', { ...window.location, assign });
    renderAt('/account/my-orders/ABCDEFGHJK');
    expect(await screen.findByText(/Págalo antes del .* se cancelará solo\./)).toBeInTheDocument();

    await userEvent.setup().click(screen.getByRole('button', { name: /Pagar 15/ }));

    await waitFor(() => expect(assign).toHaveBeenCalledWith('https://pasarela.example/1'));
    vi.unstubAllGlobals();
  });

  it('el resultado lo decide el pedido, no la dirección', async () => {
    mockApi(customer, () => ({ ...detail, status: 'Paid', paidAt: '2026-12-20T18:10:00Z' }));
    const { unmount } = renderAt('/account/my-orders/ABCDEFGHJK?payment=ok');
    expect(await screen.findByText('Pago recibido')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: /Pagar/ })).not.toBeInTheDocument();
    unmount();

    mockApi(customer, () => detail);
    renderAt('/account/my-orders/ABCDEFGHJK?payment=ok');
    expect(await screen.findByText(/estará disponible próximamente/)).toBeInTheDocument();
    expect(screen.queryByText('Pago recibido')).not.toBeInTheDocument();
  });
});
