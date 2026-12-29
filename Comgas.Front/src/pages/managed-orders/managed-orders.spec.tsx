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
  holderFullName: holder,
  pickupFullName: 'Luis Gómez Pérez',
  pickupPhone: '+53 5 123 4567',
  pickupPointName: 'COMGAS Cruces',
  productsSummary: '1 × Cilindro nuevo con gas',
  total: { amount: 105, currencyId: 'USD' },
  isNotCollected: false,
  isDelayed: false,
  statusSince: '2026-12-20T18:05:00Z',
  lastContact: null,
  allowedStatuses: [] as string[],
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
  isDelayed: false,
  statusSince: '2026-12-20T18:05:00Z',
  contactAttempts: [] as object[],
  deliveredAt: null,
  cancelledAt: null,
  contract: {
    contractNumber: 'CG-2026-000123-4',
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
    soldOutProductIds: [],
    lastItems: [],
    backOnSaleDates: [],
    isProvisional: false,
  },
  hasPickupCode: false,
  payer: { fullName: 'Ana Payer', emailMasked: 'a***@example.com' },
  lines: [
    {
      productId: 'x',
      slug: 'cilindro-nuevo-10kg',
      name: { es: 'Cilindro nuevo con gas', en: 'New cylinder with gas' },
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
    {
      occurredAt: '2026-12-20T19:00:00Z',
      type: 'Note',
      status: null,
      note: 'Llamado',
      createdByName: 'Perucho Pérez',
    },
  ],
  canRetryPayment: true,
  allowedStatuses: [],
  replaceableCylinders: [] as string[],
  canBeCancelled: false,
  isTest: false,
  refunded: { amount: 0, currencyId: 'USD' },
  refundable: { amount: 0, currencyId: 'USD' },
  contractId: 'c-1',
  holder: {
    holderFullName: 'María Pérez García',
    nationalId: '85010112345',
    phone: '+34 600 111 222',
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
  pickupPerson: {
    contactId: 'c-1',
    fullName: 'Luis Gómez Pérez',
    nationalIdMasked: '*******2345',
    phone: '+53 5 123 4567',
  },
  fullPickupPerson: {
    fullName: 'Luis Gómez Pérez',
    nationalId: '90020212345',
    phone: '+53 5 123 4567',
  },
  rowVersion: 1,
};

const points = [
  { pickupPointId: 'p-1', name: 'COMGAS Cruces' },
  { pickupPointId: 'p-2', name: 'COMGAS Trinidad' },
];

/** Responde /accounts/me con el usuario y el resto con lo que diga el test. */
const mockApi = (
  user: unknown,
  respond: (url: string, config?: unknown) => unknown,
  visiblePoints = points,
) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: unknown) => {
    if (url === '/accounts/me') {
      if (!user) throw new ApiError(401);
      return { data: user };
    }
    if (url === '/management/orders/pickup-points') return { data: visiblePoints };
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

/** La tarjeta del pedido de un cliente. */
const cardOf = async (holder: string) =>
  (await screen.findByRole('link', { name: holder })).closest<HTMLElement>('article')!;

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
    expect(screen.getByRole('tab', { name: /Pedidos abiertos/ })).toHaveAttribute(
      'aria-selected',
      'true',
    );
    const row = await screen.findByRole('link', { name: /^María Pérez García/ });
    expect(row).toHaveAttribute('href', '/account/orders/ABCDEFGHJK');
    expect(
      within(await cardOf('María Pérez García')).getByText('Pendiente de pago'),
    ).toBeInTheDocument();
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

    // Cada pestaña dice cuántos hay.
    expect(screen.getByRole('tab', { name: 'Pedidos abiertos (1)' })).toBeInTheDocument();
    expect(
      await screen.findByRole('tab', { name: 'Historial de pedidos (0)' }),
    ).toBeInTheDocument();
    await user.click(screen.getByRole('tab', { name: /Historial de pedidos/ }));

    expect(await screen.findByText('Todavía no hay pedidos terminados.')).toBeInTheDocument();
    expect(get).toHaveBeenCalledWith(
      '/management/orders',
      expect.objectContaining({
        params: expect.objectContaining({ statuses: ['Delivered', 'Cancelled', 'Refunded'] }),
      }),
    );
  });

  it('un gestor filtra por punto si lleva varios, y la dirección siempre, pero no cambia nada desde la lista', async () => {
    const orders = () =>
      page([
        {
          ...summary('ABCDEFGHJK', 'Paid', 'María Pérez García'),
          allowedStatuses: ['InWarehouse'],
        },
      ]);
    for (const own of [points.slice(0, 1), points]) {
      mockApi(manager, orders, own);
      const { unmount } = renderAt('/account/orders');
      expect(
        await screen.findByRole('button', { name: /^Pasar a En almacén/ }),
      ).toBeInTheDocument();
      expect(screen.queryAllByRole('combobox', { name: 'Punto de entrega' })).toHaveLength(
        own.length - 1,
      );
      unmount();
      vi.restoreAllMocks();
    }

    mockApi({ ...manager, role: 'AdministrativeDirector' }, orders);
    renderAt('/account/orders');
    const row = await screen.findByRole('link', { name: /^María Pérez García/ });
    expect(row).toBeInTheDocument();
    expect(screen.getByRole('combobox', { name: 'Punto de entrega' })).toBeInTheDocument();
    expect(
      screen.queryByRole('button', { name: /^Pasar a|^Avisar de|llamada/ }),
    ).not.toBeInTheDocument();
  });

  it('la dirección ve la ficha completa, sin nada que cambiar', async () => {
    let order: object = {
      ...detail,
      allowedStatuses: ['InWarehouse'],
      canBeCancelled: true,
      replaceableCylinders: ['A-1'],
      contactAttempts: [],
    };
    mockApi({ ...manager, role: 'AdministrativeDirector' }, () => order);
    const { container, unmount } = renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByRole('heading', { name: 'Pedido ABCDEFGHJK' })).toBeInTheDocument();
    expect(await screen.findByText('Llamado')).toBeInTheDocument();
    expect(screen.getByText('A-1')).toBeInTheDocument();
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
    unmount();

    order = { ...detail, timeline: [] };
    renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByRole('heading', { name: 'Pedido ABCDEFGHJK' })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Notas internas' })).not.toBeInTheDocument();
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
    const get = mockApi({ ...manager, role: 'Administrator' }, () => page([]));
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

    await user.selectOptions(screen.getByRole('combobox', { name: 'Estado' }), 'Atascado');
    await waitFor(() =>
      expect(lastParams()).toMatchObject({
        statuses: ['Placed', 'Paid', 'InWarehouse', 'ReadyForPickup', 'Incident'],
        isNotCollected: undefined,
        isDelayed: true,
      }),
    );

    await user.selectOptions(
      screen.getByRole('combobox', { name: 'Punto de entrega' }),
      'COMGAS Cruces',
    );
    await waitFor(() =>
      expect(lastParams()).toMatchObject({ pickupPointId: 'p-1', isDelayed: true }),
    );

    // Al cambiar de pestaña se conservan la búsqueda y el punto, pero no el estado.
    await user.click(screen.getByRole('tab', { name: /Historial de pedidos/ }));
    await waitFor(() =>
      expect(lastParams()).toMatchObject({
        search: 'María',
        pickupPointId: 'p-1',
        statuses: ['Delivered', 'Cancelled', 'Refunded'],
      }),
    );
    expect(screen.getByRole('combobox', { name: 'Estado' })).toHaveValue('');

    await user.click(await screen.findByRole('button', { name: 'Quitar los filtros' }));
    expect(await screen.findByText('Todavía no hay pedidos terminados.')).toBeInTheDocument();
    expect(screen.getByRole('searchbox', { name: /Buscar por código/ })).toHaveValue('');
    expect(screen.getByRole('combobox', { name: 'Punto de entrega' })).toHaveValue('');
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

    const waiting = within(await cardOf('María Pérez García'));
    expect(waiting.getByText('Recoge Luis Gómez Pérez')).toBeInTheDocument();
    expect(waiting.getByText('COMGAS Cruces')).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'Llamar al +53 5 123 4567: María Pérez García' }),
    ).toHaveAttribute('href', 'tel:+5351234567');
    expect(waiting.getByText(/Se puede recoger desde el 21 dic 2026/)).toBeInTheDocument();
    expect(waiting.getByText('Sin recoger')).toBeInTheDocument();
    const delivered = within(await cardOf('Rosa Gómez Pérez'));
    expect(delivered.queryByText('Sin recoger')).not.toBeInTheDocument();
    expect(waiting.getByText('Falta llamar')).toBeInTheDocument();
    expect(delivered.queryByText('Falta llamar')).not.toBeInTheDocument();
  });

  it('marca los atascados con su fecha y dice cómo fue el último contacto', async () => {
    mockApi(manager, () =>
      page([
        { ...summary('ABCDEFGHJK', 'InWarehouse', 'María Pérez García'), isDelayed: true },
        {
          ...summary('KJHGFEDCBA', 'ReadyForPickup', 'Rosa Gómez Pérez'),
          isNotCollected: true,
          lastContact: { occurredAt: '2026-12-22T15:00:00Z', result: 'NoAnswer' },
        },
      ]),
    );
    renderAt('/account/orders');

    const delayed = within(await cardOf('María Pérez García'));
    expect(delayed.getByText('Atascado')).toBeInTheDocument();
    expect(delayed.getByText(/En «En almacén» desde el 20 dic 2026/)).toBeInTheDocument();
    const called = within(await cardOf('Rosa Gómez Pérez'));
    expect(called.getByText(/Último contacto: No contesta \(22 dic 2026/)).toBeInTheDocument();
    expect(called.queryByText('Falta llamar')).not.toBeInTheDocument();
  });

  it('cambia el estado desde la lista y lo confirma aunque el pedido ya no esté en el filtro', async () => {
    const user = userEvent.setup();
    const paid = {
      ...summary('ABCDEFGHJK', 'Paid', 'María Pérez García'),
      allowedStatuses: ['InWarehouse', 'Incident'],
      rowVersion: 4,
    };
    let items: unknown[] = [paid, summary('KJHGFEDCBA', 'Placed', 'Rosa Gómez Pérez')];
    mockApi(manager, () => page(items));
    const post = vi.spyOn(apiClient, 'post').mockImplementation(async () => {
      items = [];
      return { data: { ...detail, status: 'InWarehouse' } };
    });
    const { container } = renderAt('/account/orders?status=Paid');

    // Solo el pedido que admite cambios se puede avanzar.
    const advance = { name: 'Pasar a En almacén: María Pérez García' };
    await user.click(await screen.findByRole('button', advance));
    expect(screen.queryByRole('button', { name: /^Pasar a|^Avisar de/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    await user.click(screen.getByRole('button', advance));
    expect(await axe(container)).toHaveNoViolations();
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(
      await screen.findByText('El pedido ABCDEFGHJK ha pasado a «En almacén».'),
    ).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /^María Pérez García/ })).not.toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/management/orders/ABCDEFGHJK/status-changes', {
      targetStatus: 'InWarehouse',
      note: null,
      rowVersion: 4,
    });
  });

  it('apunta una llamada sin salir de la lista', async () => {
    const user = userEvent.setup();
    let order: object = summary('ABCDEFGHJK', 'ReadyForPickup', 'María Pérez García');
    mockApi(manager, () => page([order]));
    const post = vi.spyOn(apiClient, 'post').mockImplementation(async () => {
      const contact = { occurredAt: '2026-12-22T15:00:00Z', result: 'WillCollect' };
      order = { ...order, lastContact: contact };
      return { data: detail };
    });
    const { container } = renderAt('/account/orders');

    const add = { name: 'Apuntar una llamada: María Pérez García' };
    await user.click(await screen.findByRole('button', add));
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    await user.click(screen.getByRole('button', add));
    const result = screen.getByRole('combobox', { name: 'Qué ha pasado' });
    expect(result).toHaveFocus();
    await user.selectOptions(result, 'Viene a recogerlo');
    expect(await axe(container)).toHaveNoViolations();
    await user.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(
      await screen.findByText('Llamada apuntada en el pedido de María Pérez García.'),
    ).toBeInTheDocument();
    expect(screen.getByText(/Último contacto: Viene a recogerlo/)).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/management/orders/ABCDEFGHJK/contact-attempts', {
      channel: 'Phone',
      result: 'WillCollect',
      note: null,
    });
    // Al empezar otra cosa, el aviso se quita.
    await user.click(screen.getByRole('button', add));
    expect(screen.queryByText(/Llamada apuntada/)).not.toBeInTheDocument();
  });

  it('en la lista también avisa si otra persona lo cambió antes', async () => {
    const user = userEvent.setup();
    let items: unknown[] = [
      { ...summary('ABCDEFGHJK', 'Paid', 'María Pérez García'), allowedStatuses: ['InWarehouse'] },
    ];
    mockApi(manager, () => page(items));
    vi.spyOn(apiClient, 'post').mockImplementation(async () => {
      items = [];
      throw new ApiError(409);
    });
    renderAt('/account/orders?status=Paid');

    await user.click(await screen.findByRole('button', { name: /^Pasar a En almacén/ }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('El pedido ha cambiado');
  });

  it('avisa si no se pueden cargar', async () => {
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      if (url === '/accounts/me') return { data: manager };
      throw new ApiError(500);
    });
    renderAt('/account/orders');

    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos podido cargar');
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

    await screen.findByRole('link', { name: /^María Pérez García/ });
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
    expect(await screen.findByText('María Pérez García')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+34 600 111 222' })).toBeInTheDocument();
    expect(screen.getByText('ana@example.com')).toBeInTheDocument();
    expect(screen.getByText('España')).toBeInTheDocument();
    expect(screen.getByText('Luis Gómez Pérez')).toBeInTheDocument();
    expect(screen.getByText('90020212345')).toBeInTheDocument();
    expect(screen.getByText('Luis Gómez Pérez')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+53 5 123 4567' })).toHaveAttribute(
      'href',
      'tel:+5351234567',
    );
    expect(screen.getByText('COMGAS Cruces')).toBeInTheDocument();
    expect(screen.getByRole('rowheader', { name: 'Cilindro nuevo con gas' })).toBeInTheDocument();
    // La nota sale en su apartado, no en el historial.
    expect(screen.getByText('Llamado').closest('section')).toHaveAccessibleName('Notas internas');
    expect(screen.getByText(/· Perucho Pérez$/)).toBeInTheDocument();
    expect(screen.getByText(/Este pedido está pendiente de pago/)).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: 'Cambiar el estado' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Volver a los pedidos' })).toHaveAttribute(
      'href',
      '/account/orders',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('cambia el estado con confirmación, y una incidencia pide el motivo', async () => {
    const user = userEvent.setup();
    let current = { ...detail, status: 'Paid', allowedStatuses: ['InWarehouse', 'Incident'] };
    mockApi(manager, () => current);
    const post = vi.spyOn(apiClient, 'post').mockImplementation(async () => {
      current = { ...current, status: 'Incident', allowedStatuses: ['InWarehouse'], rowVersion: 2 };
      return { data: current };
    });
    const { container } = renderAt('/account/orders/ABCDEFGHJK');

    await user.click(await screen.findByRole('button', { name: 'Pasar a En almacén' }));
    expect(screen.getByText('El pedido pasará de «Pagado» a «En almacén».')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Confirmar' })).toBeEnabled();
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(post).not.toHaveBeenCalled();

    await user.click(screen.getByRole('button', { name: 'Avisar de una incidencia' }));
    expect(screen.getByRole('button', { name: 'Confirmar' })).toBeDisabled();
    await user.type(screen.getByRole('textbox', { name: /Motivo/ }), ' Cilindro golpeado ');
    expect(await axe(container)).toHaveNoViolations();
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(await screen.findByText('Incidencia')).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/management/orders/ABCDEFGHJK/status-changes', {
      targetStatus: 'Incident',
      note: 'Cilindro golpeado',
      rowVersion: 1,
    });
    expect(screen.queryByRole('textbox', { name: /Motivo/ })).not.toBeInTheDocument();
  });

  it.each([
    [409, 'El pedido ha cambiado mientras lo mirabas'],
    [500, 'No hemos podido cambiar el estado'],
  ])('si el cambio falla con %i, lo explica', async (status, message) => {
    const user = userEvent.setup();
    mockApi(manager, () => ({ ...detail, status: 'Paid', allowedStatuses: ['InWarehouse'] }));
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(status));
    renderAt('/account/orders/ABCDEFGHJK');

    await user.click(await screen.findByRole('button', { name: 'Pasar a En almacén' }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent(message);
  });

  it('si otra persona lo cambió antes, muestra cómo está ahora y sigue avisando', async () => {
    const user = userEvent.setup();
    let current: object = { ...detail, status: 'Paid', allowedStatuses: ['InWarehouse'] };
    mockApi(manager, () => current);
    vi.spyOn(apiClient, 'post').mockImplementation(async () => {
      current = { ...detail, status: 'Delivered', allowedStatuses: [], rowVersion: 2 };
      throw new ApiError(409);
    });
    renderAt('/account/orders/ABCDEFGHJK');

    await user.click(await screen.findByRole('button', { name: 'Pasar a En almacén' }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(await screen.findByText('Entregado')).toBeInTheDocument();
    expect(screen.getByRole('alert')).toHaveTextContent('El pedido ha cambiado');
    expect(screen.queryByRole('button', { name: 'Confirmar' })).not.toBeInTheDocument();
  });

  it('guarda una nota interna sin cambiar el estado, y conserva el texto si falla', async () => {
    const user = userEvent.setup();
    mockApi(manager, () => detail);
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(500))
      .mockResolvedValue({
        data: {
          ...detail,
          timeline: [
            ...detail.timeline,
            { occurredAt: '2026-12-21T10:00:00Z', type: 'Note', note: 'No contesta' },
          ],
        },
      });
    const { container } = renderAt('/account/orders/ABCDEFGHJK');

    // El formulario solo se abre al usarlo.
    const add = await screen.findByRole('button', { name: 'Añadir una nota' });
    expect(screen.queryByRole('textbox', { name: 'Nueva nota' })).not.toBeInTheDocument();
    await user.click(add);
    const field = screen.getByRole('textbox', { name: 'Nueva nota' });
    expect(field).toHaveFocus();
    const save = screen.getByRole('button', { name: 'Guardar' });
    expect(save).toBeDisabled();
    await user.type(field, ' No contesta ');
    await user.click(save);
    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos podido guardar la nota');
    expect(field).toHaveValue(' No contesta ');

    await user.click(save);
    await waitFor(() => expect(field).not.toBeInTheDocument());
    expect(post).toHaveBeenLastCalledWith('/management/orders/ABCDEFGHJK/notes', {
      note: 'No contesta',
    });
    const notes = within(screen.getByRole('region', { name: 'Notas internas' }));
    expect(
      notes.getAllByRole('listitem').map((item) => item.querySelector('p')?.textContent),
    ).toEqual(['No contesta', 'Llamado']);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('apunta una llamada, conserva lo escrito si falla y la muestra aparte del historial', async () => {
    const user = userEvent.setup();
    const attempt = { occurredAt: '2026-12-21T09:00:00Z', channel: 'Phone', result: 'NoAnswer' };
    const waiting = {
      ...detail,
      status: 'Paid',
      isDelayed: true,
      contactAttempts: [{ ...attempt, createdByName: 'Perucho Pérez' }],
      timeline: [
        ...detail.timeline,
        { occurredAt: '2026-12-21T08:00:00Z', type: 'NotCollected' },
        { occurredAt: attempt.occurredAt, type: 'ContactAttempt' },
      ],
    };
    const saved = {
      ...waiting,
      contactAttempts: [
        ...waiting.contactAttempts,
        {
          occurredAt: '2026-12-22T09:00:00Z',
          channel: 'WhatsApp',
          result: 'WillCollect',
          note: 'Mañana',
        },
      ],
    };
    let current: object = waiting;
    mockApi(manager, () => current);
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(500))
      .mockImplementation(async () => {
        current = saved;
        return { data: saved };
      });
    const { container } = renderAt('/account/orders/ABCDEFGHJK');

    const contacts = within(await screen.findByRole('region', { name: 'Llamadas y contactos' }));
    expect(screen.getByText('Atascado')).toBeInTheDocument();
    expect(contacts.getByText(/· Perucho Pérez$/)).toBeInTheDocument();
    expect(screen.getByText('Más de 72 horas sin recoger')).toBeInTheDocument();
    expect(screen.queryByText('Novedad')).not.toBeInTheDocument();

    await user.click(contacts.getByRole('button', { name: 'Apuntar una llamada' }));
    const save = contacts.getByRole('button', { name: 'Guardar' });
    expect(save).toBeDisabled();
    await user.selectOptions(contacts.getByRole('combobox', { name: 'Cómo' }), 'WhatsApp');
    await user.selectOptions(
      contacts.getByRole('combobox', { name: 'Qué ha pasado' }),
      'Viene a recogerlo',
    );
    const note = contacts.getByRole('textbox', { name: 'Nota (opcional)' });
    await user.type(note, ' Mañana ');
    await user.click(save);
    expect(await contacts.findByRole('alert')).toHaveTextContent('No hemos podido guardar');
    expect(note).toHaveValue(' Mañana ');

    await user.click(save);
    await waitFor(() => expect(note).not.toBeInTheDocument());
    expect(post).toHaveBeenLastCalledWith('/management/orders/ABCDEFGHJK/contact-attempts', {
      channel: 'WhatsApp',
      result: 'WillCollect',
      note: 'Mañana',
    });
    expect(
      contacts.getAllByRole('listitem').map((item) => item.querySelector('p')?.textContent),
    ).toEqual(['Viene a recogerlo (WhatsApp): Mañana', 'No contesta (Teléfono)']);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('en un pedido terminado los contactos solo se consultan, y sin ninguno no hay apartado', async () => {
    const contact = { occurredAt: '2026-12-21T09:00:00Z', channel: 'Email', result: 'Reached' };
    mockApi(manager, () => ({ ...detail, status: 'Delivered', contactAttempts: [contact] }));
    const { unmount } = renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByText('He hablado con quien recoge')).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Apuntar una llamada' })).not.toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    mockApi(manager, () => ({ ...detail, status: 'Delivered' }));
    renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByRole('region', { name: 'Notas internas' })).toBeInTheDocument();
    expect(screen.queryByText('Llamadas y contactos')).not.toBeInTheDocument();
  });

  it('si va un mensajero, da sus datos y los de la persona en cuyo nombre recoge', async () => {
    mockApi(manager, () => ({
      ...detail,
      fullMessenger: {
        fullName: 'Luis Mensajero',
        nationalId: '88020254321',
        phone: '+5358888888',
      },
    }));
    renderAt('/account/orders/ABCDEFGHJK');

    expect(await screen.findByText('Luis Mensajero')).toBeInTheDocument();
    expect(screen.getByText('88020254321')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+5358888888' })).toBeInTheDocument();
    expect(screen.getByText('En nombre de').nextSibling).toHaveTextContent('Luis Gómez Pérez');
  });

  it('marca el que nadie ha recogido, y vale sin el teléfono del cliente', async () => {
    mockApi(manager, () => ({
      ...detail,
      status: 'ReadyForPickup',
      isNotCollected: true,
      holder: { ...detail.holder, phone: null, nationalId: null, address: null },
    }));
    renderAt('/account/orders/ABCDEFGHJK');

    expect(await screen.findByText('Sin recoger')).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: /^\+/ })).toHaveLength(1);
  });

  it('marca los pedidos de prueba en el listado', async () => {
    mockApi(manager, () => ({
      pageIndex: 0,
      totalCount: 1,
      totalPages: 1,
      items: [{ ...summary('ABCDEFGHJK', 'Paid', 'María Pérez García'), isTest: true }],
    }));
    renderAt('/account/orders');
    expect(await screen.findByText('Prueba')).toBeInTheDocument();
  });

  it('avisa en la ficha de que un pedido es de prueba', async () => {
    mockApi(manager, () => ({ ...detail, isTest: true }));
    renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByText('Prueba')).toBeInTheDocument();
    expect(screen.getByText(/no se ha cobrado nada/)).toBeInTheDocument();
  });

  it('filtra en el historial los cancelados con dinero por devolver', async () => {
    const get = mockApi(manager, () => ({
      pageIndex: 0,
      totalCount: 1,
      totalPages: 1,
      items: [
        {
          ...summary('ABCDEFGHJK', 'Cancelled', 'María Pérez García'),
          pendingRefund: { amount: 39, currencyId: 'USD' },
        },
      ],
    }));
    renderAt('/account/orders?tab=history&status=RefundPending');
    expect(await screen.findByText('Faltan por devolver 39 US$.')).toBeInTheDocument();
    expect(screen.getByRole('combobox', { name: 'Estado' })).toHaveDisplayValue('Por devolver');
    expect(get).toHaveBeenCalledWith(
      '/management/orders',
      expect.objectContaining({
        params: expect.objectContaining({
          isRefundPending: true,
          statuses: ['Delivered', 'Cancelled', 'Refunded'],
        }),
      }),
    );
  });

  it('cancela un pedido pagado con su motivo, y el gestor no puede devolver el dinero', async () => {
    const user = userEvent.setup();
    const paid = { ...detail, status: 'Paid', paidAt: detail.createdAt, canBeCancelled: true };
    mockApi(manager, () => paid);
    const post = vi.spyOn(apiClient, 'post');
    const { container } = renderAt('/account/orders/ABCDEFGHJK');
    await user.click(await screen.findByRole('button', { name: 'Cancelar el pedido' }));
    await user.click(screen.getByRole('button', { name: 'No, volver' }));
    await user.click(screen.getByRole('button', { name: 'Cancelar el pedido' }));
    expect(screen.getByText(/un administrador tiene que devolver el dinero/)).toBeInTheDocument();
    const confirm = screen.getByRole('button', { name: 'Sí, cancelarlo' });
    expect(confirm).toBeDisabled();
    await user.type(screen.getByLabelText(/Motivo/), 'Se arrepintió');
    expect(await axe(container)).toHaveNoViolations();
    post.mockRejectedValueOnce(new ApiError(409));
    await user.click(confirm);
    expect(await screen.findByText(/Revísalo antes de cancelarlo/)).toBeInTheDocument();
    post.mockRejectedValueOnce(new ApiError(500));
    await user.click(confirm);
    expect(await screen.findByText(/No hemos podido cancelarlo/)).toBeInTheDocument();
    post.mockResolvedValueOnce({
      data: {
        ...paid,
        status: 'Cancelled',
        canBeCancelled: false,
        refundable: { amount: 105, currencyId: 'USD' },
      },
    });
    await user.click(confirm);
    expect(
      await screen.findByText('Faltan por devolver 105 US$. Lo hace un administrador.'),
    ).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith('/management/orders/ABCDEFGHJK/cancellations', {
      reason: 'Se arrepintió',
      rowVersion: 1,
    });
    expect(screen.queryByRole('button', { name: 'Devolver el dinero' })).not.toBeInTheDocument();
  });

  it('el administrador devuelve el dinero de un pedido cancelado', async () => {
    const user = userEvent.setup();
    const cancelled = {
      ...detail,
      status: 'Cancelled',
      refundable: { amount: 105, currencyId: 'USD' },
    };
    mockApi({ ...manager, role: 'Administrator' }, () => cancelled);
    const post = vi.spyOn(apiClient, 'post');
    const { container } = renderAt('/account/orders/ABCDEFGHJK');
    await user.click(await screen.findByRole('button', { name: 'Devolver el dinero' }));
    const amount = screen.getByLabelText(/Importe/);
    expect(amount).toHaveValue('105');
    const save = screen.getByRole('button', { name: 'Devolver' });
    for (const wrong of ['106', '0', '1,234', 'x']) {
      await user.clear(amount);
      await user.type(amount, wrong);
      await user.click(save);
      expect(screen.getByText('Escribe un importe de hasta 105 US$.')).toBeInTheDocument();
    }
    expect(screen.getByText('Escribe el motivo.')).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
    expect(post).not.toHaveBeenCalled();

    await user.clear(amount);
    await user.type(amount, '105,00');
    await user.type(screen.getByLabelText(/Motivo/), 'Se arrepintió');
    for (const [error, text] of [
      [new ApiError(409, { code: 'PaymentGatewayError' }), /La pasarela no ha devuelto todo/],
      [new ApiError(409, { code: 'ConcurrentUpdate' }), /El pedido ha cambiado mientras tanto/],
      [new ApiError(500), /No hemos podido devolver el dinero/],
    ] as const) {
      post.mockRejectedValueOnce(error);
      await user.click(save);
      expect(await screen.findByText(text)).toBeInTheDocument();
    }
    post.mockResolvedValueOnce({
      data: {
        ...cancelled,
        status: 'Refunded',
        refunded: { amount: 105, currencyId: 'USD' },
        refundable: { amount: 0, currencyId: 'USD' },
      },
    });
    await user.click(save);
    expect(await screen.findByText(/^Dinero devuelto\. Se avisará/)).toBeInTheDocument();
    expect(screen.getByText('Devuelto: 105 US$')).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith('/management/orders/ABCDEFGHJK/refunds', {
      amount: 105,
      reason: 'Se arrepintió',
      rowVersion: 1,
    });
  });

  it('una devolución parcial se escribe a mano, se puede cerrar y queda en el historial', async () => {
    const user = userEvent.setup();
    mockApi({ ...manager, role: 'Administrator' }, () => ({
      ...detail,
      status: 'Delivered',
      refunded: { amount: 5, currencyId: 'USD' },
      refundable: { amount: 100, currencyId: 'USD' },
      timeline: [
        {
          occurredAt: '2026-12-22T19:00:00Z',
          type: 'Refund',
          status: null,
          note: '5.00 USD. Descuento',
        },
      ],
    }));
    renderAt('/account/orders/ABCDEFGHJK');
    expect(await screen.findByText('Dinero devuelto: 5.00 USD. Descuento')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Devolver el dinero' }));
    expect(screen.getByLabelText(/Importe/)).toHaveValue('');
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.queryByLabelText(/Importe/)).not.toBeInTheDocument();
  });

  it('cambia un cilindro defectuoso y lo deja en el historial', async () => {
    const user = userEvent.setup();
    const delivered = {
      ...detail,
      status: 'Delivered',
      replaceableCylinders: ['MALO-1', 'OTRO-2'],
      rowVersion: 5,
    };
    mockApi(manager, () => delivered);
    const post = vi.spyOn(apiClient, 'post');
    const { container } = renderAt('/account/orders/ABCDEFGHJK');
    await user.click(await screen.findByRole('button', { name: 'Cambiar un cilindro defectuoso' }));
    const save = screen.getByRole('button', { name: 'Cambiar el cilindro' });
    await user.click(save);
    expect(screen.getByText('Elige el cilindro que devuelve.')).toBeInTheDocument();
    expect(screen.getByText('Escribe el número del cilindro.')).toBeInTheDocument();
    expect(screen.getByText('Escribe el motivo.')).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
    expect(post).not.toHaveBeenCalled();

    await user.selectOptions(screen.getByLabelText(/Cilindro que devuelve/), 'MALO-1');
    await user.type(screen.getByLabelText(/Número del cilindro/), 'BUENO-1');
    await user.type(screen.getByLabelText(/Peso en la báscula/), '22,5');
    await user.type(screen.getByLabelText(/Motivo/), 'Fuga');
    post.mockRejectedValueOnce(
      new ApiError(409, { code: 'CylinderUnderweight', details: { serialNumber: 'BUENO-1' } }),
    );
    await user.click(save);
    expect(await screen.findByText(/Al cilindro BUENO-1 le falta gas/)).toBeInTheDocument();
    post.mockRejectedValueOnce(new ApiError(409, { code: 'ConcurrentUpdate' }));
    await user.click(save);
    expect(await screen.findByText(/El pedido ha cambiado mientras tanto/)).toBeInTheDocument();
    post.mockRejectedValueOnce(new ApiError(500));
    await user.click(save);
    expect(await screen.findByText(/No hemos podido guardar el cambio/)).toBeInTheDocument();

    post.mockResolvedValueOnce({
      data: {
        ...delivered,
        replaceableCylinders: ['BUENO-1', 'OTRO-2'],
        timeline: [
          {
            occurredAt: '2026-12-22T19:00:00Z',
            type: 'CylinderReplaced',
            status: null,
            note: 'MALO-1 por BUENO-1. Fuga',
          },
        ],
      },
    });
    await user.click(save);
    expect(await screen.findByText(/^Cilindro cambiado\. Aparta/)).toBeInTheDocument();
    expect(screen.getByText('Cilindro cambiado: MALO-1 por BUENO-1. Fuga')).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith('/management/orders/ABCDEFGHJK/cylinder-replacements', {
      returnedSerialNumber: 'MALO-1',
      deliveredCylinder: {
        serialNumber: 'BUENO-1',
        grossWeightKilograms: 22.5,
        tareWeightKilograms: null,
      },
      reason: 'Fuga',
      rowVersion: 5,
    });
  });

  it('con un solo cilindro ya sale elegido, y se puede cancelar', async () => {
    const user = userEvent.setup();
    mockApi(manager, () => ({ ...detail, status: 'Delivered', replaceableCylinders: ['MALO-1'] }));
    renderAt('/account/orders/ABCDEFGHJK');
    await user.click(await screen.findByRole('button', { name: 'Cambiar un cilindro defectuoso' }));
    expect(screen.getByLabelText(/Cilindro que devuelve/)).toHaveValue('MALO-1');
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.queryByLabelText(/Cilindro que devuelve/)).not.toBeInTheDocument();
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
