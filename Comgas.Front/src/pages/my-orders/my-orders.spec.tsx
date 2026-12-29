import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { toPngFile } from 'libs/qr-image';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { MyOrder } from './my-order';
import { MyOrders } from './my-orders';

// jsdom no dibuja: la conversión se prueba en el navegador (e2e).
vi.mock('libs/qr-image', () => ({ toPngFile: vi.fn() }));
beforeEach(() => vi.mocked(toPngFile).mockRejectedValue(new Error('sin imagen')));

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
  pickupPointName: 'COMGAS Cruces',
  pickupFullName: 'Yamila Rodríguez López',
  total: { amount: 15, currencyId: 'USD' },
  itemsQuantity: 3,
  lines: [
    { name: { es: 'Recarga de 10 kg', en: '10 kg refill' }, itemsQuantity: 2 },
    { name: { es: 'Módulo de instalación', en: 'Installation module' }, itemsQuantity: 1 },
  ],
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
  contract: { contractNumber: 'CG-2027-000102-5' },
  pickupPoint: {
    pickupPointId: 'p-1',
    code: 'CRU',
    name: 'COMGAS Cruces',
    municipalityName: 'Cruces',
    provinceName: 'Cienfuegos',
    address: 'Calle Martí 12',
    openingHours: [],
    availableProductIds: [],
    soldOutProductIds: [],
    lastItems: [],
    backOnSaleDates: [],
    isProvisional: false,
  },
  hasPickupCode: false,
  payer: { fullName: 'Lucía Rodríguez', emailMasked: 'c***@example.com' },
  pickupPerson: {
    contactId: 'c-1',
    fullName: 'María Pérez García',
    nationalIdMasked: '*******2345',
    phone: '+5350000101',
  },
  lines: [
    {
      productId: 'x',
      slug: 'recarga-10kg',
      name: { es: 'Recarga de 10 kg', en: '10 kg refill' },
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

const messenger = {
  contactId: 'c-2',
  fullName: 'Luis Mensajero',
  nationalIdMasked: '*******4321',
  phone: '+5358888888',
};

describe('MyOrders', () => {
  afterEach(() => vi.restoreAllMocks());

  /** Responde a cada listado con lo suyo. */
  const mockLists = (pending: unknown, history: unknown) =>
    mockApi(customer, (_, config) =>
      (config as { params: { isClosed: boolean } }).params.isClosed ? history : pending,
    );

  it('separa los pendientes del historial, los más antiguos primero, con enlace a su ficha', async () => {
    const get = mockLists(
      page([summary('ABCDEFGHJK', 'Placed')]),
      page([summary('BBB', 'Delivered'), summary('CCC', 'Cancelled')]),
    );
    const { container } = renderAt('/account/my-orders');

    const tab = await screen.findByRole('tab', { name: 'Pedidos pendientes (1)' });
    expect(tab).toHaveAttribute('aria-selected', 'true');
    expect(screen.getByRole('link', { name: 'Ver el pedido ABCDEFGHJK' })).toHaveAttribute(
      'href',
      '/account/my-orders/ABCDEFGHJK',
    );
    const row = screen.getByRole('listitem');
    expect(row).toHaveTextContent('Punto de entregaCOMGAS Cruces');
    expect(row).toHaveTextContent('Quién recogeYamila Rodríguez López');
    expect(row).not.toHaveTextContent('CG-2027');
    expect(row).toHaveTextContent('2 × Recarga de 10 kg1 × Módulo de instalación');
    expect(row).toHaveTextContent('Pendiente de pago');
    expect(screen.getAllByRole('listitem')).toHaveLength(1);
    expect(await axe(container)).toHaveNoViolations();

    await userEvent.click(screen.getByRole('tab', { name: 'Historial de pedidos (2)' }));
    const history = within(screen.getByRole('tabpanel', { name: 'Historial de pedidos (2)' }));
    expect(history.getAllByRole('listitem')).toHaveLength(2);
    expect(screen.queryByRole('link', { name: /ABCDEFGHJK/ })).not.toBeInTheDocument();
    // Solo se repite lo entregado.
    const repeat = screen.getAllByRole('link', { name: /Repetir el pedido/ });
    expect(repeat).toHaveLength(1);
    expect(repeat[0]).toHaveAttribute('href', '/buy?repeat=BBB');

    [false, true].forEach((isClosed) =>
      expect(get).toHaveBeenCalledWith('/orders', {
        params: { pageIndex: 0, pageSize: 20, isClosed, oldestFirst: true },
      }),
    );
  });

  it('pasa de página, y al cambiar de pestaña empieza por la primera', async () => {
    const get = mockApi(customer, (_, config) => {
      const { isClosed, pageIndex } = (
        config as { params: { isClosed: boolean; pageIndex: number } }
      ).params;
      return { ...page([summary(isClosed ? 'BBB' : 'AAA', 'Paid')], 2), pageIndex };
    });
    renderAt('/account/my-orders?tab=history');

    await userEvent.click(await screen.findByRole('button', { name: 'Siguiente' }));
    await waitFor(() =>
      expect(get).toHaveBeenCalledWith('/orders', {
        params: { pageIndex: 1, pageSize: 20, isClosed: true, oldestFirst: true },
      }),
    );
    expect(await screen.findByText(/Página 2 de 2/)).toBeInTheDocument();

    await userEvent.click(screen.getByRole('tab', { name: /Pedidos pendientes/ }));
    expect(await screen.findByText(/Página 1 de 2/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /AAA/ })).toBeInTheDocument();
  });

  it('sin pendientes lo dice, y la otra pestaña enseña cuántos hay', async () => {
    mockLists(page([]), page([summary('BBB', 'Delivered')]));
    renderAt('/account/my-orders');

    expect(await screen.findByText('No tienes pedidos pendientes.')).toBeInTheDocument();
    expect(screen.getByRole('tab', { name: 'Historial de pedidos (1)' })).toBeInTheDocument();
    expect(screen.queryByText('Todavía no has hecho ningún pedido.')).not.toBeInTheDocument();
  });

  it('sin pedidos invita a comprar', async () => {
    mockApi(customer, () => page([]));
    renderAt('/account/my-orders');

    expect(await screen.findByText('Todavía no has hecho ningún pedido.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Comprar' })).toHaveAttribute('href', '/buy');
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

  it('muestra el pedido con quién lo recoge, sin su carné completo', async () => {
    const get = mockApi(customer, () => detail);
    const { container } = renderAt('/account/my-orders/ABCDEFGHJK');

    expect(await screen.findByRole('heading', { name: 'Pedido ABCDEFGHJK' })).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith('/orders/ABCDEFGHJK');
    expect(await screen.findByText('María Pérez García (*******2345)')).toBeInTheDocument();
    expect(screen.getByText('Falta pagarlo')).toBeInTheDocument();
    expect(screen.getByText(/2 cilindros vacíos/)).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /Repetir el pedido/ })).not.toBeInTheDocument();
    expect(screen.getByText('COMGAS Cruces')).toBeInTheDocument();
    expect(screen.getByRole('rowheader', { name: 'Recarga de 10 kg' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Volver a mis pedidos' })).toHaveAttribute(
      'href',
      '/account/my-orders',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it.each([
    [{ status: 'Paid' }, 'Estamos preparando tu pedido', 'Pagado'],
    [
      { status: 'InWarehouse', pickupAvailableFrom: '2026-12-21T13:00:00Z' },
      /como muy tarde el 21 dic 2026/,
      'En almacén',
    ],
    [{ status: 'ReadyForPickup' }, 'Ya puedes recogerlo', 'Listo para recoger'],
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
    expect(screen.getByRole('link', { name: /Repetir el pedido/ })).toHaveAttribute(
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
    expect(screen.getByText(/otra persona con su propio carné/)).toBeInTheDocument();
    expect(screen.queryByText(/cilindros? vacío/)).not.toBeInTheDocument();
  });

  it('si va un mensajero, solo tiene que llevar su carné y el código', async () => {
    mockApi(customer, () => ({ ...detail, messenger }));
    renderAt('/account/my-orders/ABCDEFGHJK');

    expect(await screen.findByText(/carné de identidad de Luis Mensajero/)).toBeInTheDocument();
    expect(screen.queryByText(/otra persona/)).not.toBeInTheDocument();
    expect(screen.getByText('Luis Mensajero (*******4321)')).toBeInTheDocument();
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

  describe('enviar el código a quien recoge', () => {
    const png = new File(['png'], 'comgas-ABCDEFGHJK.png', { type: 'image/png' });
    const paid = (changes: object = {}) =>
      mockApi(customer, (url) =>
        url.endsWith('/pickup-code')
          ? { qrSvg: '<svg viewBox="0 0 1 1"/>', verificationCode: 'ABC234' }
          : { ...detail, status: 'Paid', hasPickupCode: true, ...changes },
      );
    const whatsApp = async () => {
      const link = await screen.findByRole('link', { name: /Enviar por WhatsApp/ });
      return { link, url: new URL(link.getAttribute('href')!) };
    };
    afterEach(() => vi.unstubAllGlobals());

    it('por WhatsApp, a su teléfono y con todo lo que necesita', async () => {
      paid({
        pickupAvailableFrom: '2026-12-21T18:05:00Z',
        pickupPoint: {
          ...detail.pickupPoint,
          openingHours: [{ weekDay: 'Monday', opensAt: '08:00', closesAt: '16:00' }],
        },
      });
      renderAt('/account/my-orders/ABCDEFGHJK');

      const { link, url } = await whatsApp();
      expect(link).toHaveAccessibleName(/a María Pérez García/);
      expect(link).toHaveAttribute('rel', 'noopener noreferrer');
      expect(url.origin + url.pathname).toBe('https://wa.me/5350000101');
      const text = url.searchParams.get('text')!;
      expect(text).toContain('Hola, María Pérez García.');
      expect(text).toContain('COMGAS Cruces, Calle Martí 12');
      expect(text).toContain('di estos dos códigos: ABCDEFGHJK y ABC234');
      expect(text).toMatch(/como muy tarde el 21 dic 2026, 13:05/);
      expect(text).toContain('una vez entregado no se devuelve');
      expect(text).toContain('Horario: Lunes, de 08:00 a 16:00');
      expect(text).toContain('2 cilindros vacíos');
      // Sin imagen (no se ha podido crear) queda solo el mensaje.
      expect(screen.queryByRole('button', { name: /imagen del QR/ })).not.toBeInTheDocument();
    });

    it('si va un mensajero, el mensaje es para él y dice en nombre de quién va', async () => {
      paid({ messenger });
      renderAt('/account/my-orders/ABCDEFGHJK');

      const { link, url } = await whatsApp();
      expect(link).toHaveAccessibleName(/a Luis Mensajero/);
      expect(url.pathname).toBe('/5358888888');
      const text = url.searchParams.get('text')!;
      expect(text).toContain('Hola, Luis Mensajero.');
      expect(text).toContain('Lo recoges en nombre de María Pérez García.');
      expect(text).toContain('Lleva tu carné de identidad.');
    });

    it('sin punto, fecha ni cilindros, el mensaje no los nombra', async () => {
      paid({ pickupPoint: null, expectedReturnedCylindersQuantity: 0 });
      renderAt('/account/my-orders/ABCDEFGHJK');

      const text = (await whatsApp()).url.searchParams.get('text')!;
      expect(text).not.toMatch(/Dónde|muy tarde|Horario|cilindro/);
    });

    it('en el móvil comparte la imagen; si se cierra el menú no pasa nada', async () => {
      const share = vi.fn().mockRejectedValue(new Error('AbortError'));
      Object.assign(navigator, { share, canShare: () => true });
      vi.mocked(toPngFile).mockResolvedValue(png);
      paid();
      renderAt('/account/my-orders/ABCDEFGHJK');

      await userEvent.click(await screen.findByRole('button', { name: /Compartir la imagen/ }));
      expect(share).toHaveBeenCalledWith({
        files: [png],
        text: expect.stringContaining('ABC234') as string,
      });
      Reflect.deleteProperty(navigator, 'share');
      Reflect.deleteProperty(navigator, 'canShare');
    });

    it('donde no se puede compartir, descarga la imagen', async () => {
      const click = vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(() => {});
      URL.createObjectURL = vi.fn(() => 'blob:qr');
      URL.revokeObjectURL = vi.fn();
      vi.mocked(toPngFile).mockResolvedValue(png);
      paid();
      renderAt('/account/my-orders/ABCDEFGHJK');

      await userEvent.click(await screen.findByRole('button', { name: /Descargar la imagen/ }));
      expect(click).toHaveBeenCalledOnce();
      expect(URL.createObjectURL).toHaveBeenCalledWith(png);
    });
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
