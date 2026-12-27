import { screen, within } from '@testing-library/react';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { StaffDashboard } from './staff-dashboard';

const manager = {
  userId: 'u-1',
  email: 'perucho@comgas.example',
  fullName: 'Perucho Pérez',
  role: 'Manager',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

const order = (code: string, status: string, holder: string, isNotCollected = false) => ({
  reservationCode: code,
  status,
  createdAt: '2026-12-20T18:05:00Z',
  contractNumber: 'CG-2026-000123-4',
  holderFullName: holder,
  pickupFullName: 'Luis Gómez Pérez',
  pickupPhone: '+5355000001',
  pickupPointName: 'COMGAS Cruces',
  productsSummary: '1 × Recarga',
  total: { amount: 39, currencyId: 'USD' },
  isNotCollected,
  isDelayed: false,
  statusSince: '2026-12-20T18:05:00Z',
  lastContact: null,
  allowedStatuses: [],
  rowVersion: 1,
});

const page = (items: unknown[]) => ({
  pageIndex: 0,
  totalCount: items.length,
  totalPages: 1,
  items,
});

type Data = {
  counts: unknown;
  latest: unknown[];
  notCollected: unknown[];
  delayed: unknown[];
  refunds?: unknown[];
};

const renderDashboard = (user: object, data: Data | null) => {
  const get = vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?) => {
    if (url === '/accounts/me') return { data: user };
    if (!data) throw new ApiError(500);
    if (url === '/management/orders/status-counts') return { data: data.counts };
    const params = config?.params as {
      isNotCollected?: boolean;
      isDelayed?: boolean;
      isRefundPending?: boolean;
    };
    if (params.isRefundPending) return { data: page(data.refunds ?? []) };
    if (params.isDelayed) return { data: page(data.delayed) };
    return { data: page(params.isNotCollected ? data.notCollected : data.latest) };
  });
  const result = renderWithProviders(
    <Routes>
      <Route path="/account/dashboard" element={<StaffDashboard />} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
    </Routes>,
    { route: '/account/dashboard' },
  );
  return { ...result, get };
};

describe('StaffDashboard', () => {
  afterEach(() => vi.restoreAllMocks());

  it('avisa al gestor que todavía no tiene punto de entrega', async () => {
    const data = { counts: [], latest: [], notCollected: [], delayed: [] };
    const { unmount } = renderDashboard(manager, data);
    expect(await screen.findByText('Todavía no tienes un punto de entrega')).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    renderDashboard({ ...manager, pickupPointIds: ['p-1'] }, data);
    expect(await screen.findByText('Hola, Perucho')).toBeInTheDocument();
    expect(screen.queryByText('Todavía no tienes un punto de entrega')).not.toBeInTheDocument();
  });

  it('resume los pedidos, enlaza cada estado y muestra los últimos y los que nadie ha recogido', async () => {
    const { container, get } = renderDashboard(manager, {
      counts: [
        {
          status: 'Placed',
          ordersQuantity: 2,
          notCollectedQuantity: 0,
          delayedQuantity: 0,
          refundPendingQuantity: 0,
        },
        {
          status: 'Paid',
          ordersQuantity: 2,
          notCollectedQuantity: 0,
          delayedQuantity: 1,
          refundPendingQuantity: 0,
        },
        {
          status: 'InWarehouse',
          ordersQuantity: 3,
          notCollectedQuantity: 0,
          delayedQuantity: 2,
          refundPendingQuantity: 0,
        },
        {
          status: 'ReadyForPickup',
          ordersQuantity: 4,
          notCollectedQuantity: 1,
          delayedQuantity: 0,
          refundPendingQuantity: 0,
        },
        {
          status: 'Delivered',
          ordersQuantity: 3,
          notCollectedQuantity: 1,
          delayedQuantity: 0,
          refundPendingQuantity: 0,
        },
      ],
      latest: [order('ABCDEFGHJK', 'Placed', 'María Pérez García')],
      notCollected: [order('KJHGFEDCBA', 'ReadyForPickup', 'Rosa Gómez Pérez', true)],
      delayed: [order('DEFGHJKABC', 'Paid', 'Ernesto Suárez Vega')],
    });

    expect(await screen.findByRole('heading', { level: 1, name: 'Hola, Perucho' })).toBeVisible();
    const summary = within(await screen.findByRole('region', { name: 'Pedidos por estado' }));
    expect(summary.getByText('Pedidos abiertos').nextSibling).toHaveTextContent('11');
    expect(summary.getByText('Pedidos en total').nextSibling).toHaveTextContent('14');
    expect(summary.getAllByRole('link').map((link) => link.textContent)).toEqual([
      'Pendiente de pago 2',
      'Pagado 2',
      'En almacén 3',
      'Listo para recoger 4',
      'Incidencia 0',
      'Entregados 3',
      'Sin recoger 1',
      'Atascados 3',
      'Por devolver 0',
    ]);
    expect(summary.getByRole('link', { name: /Sin recoger/ })).toHaveAttribute(
      'href',
      '/account/orders?status=NotCollected',
    );

    expect(summary.getByRole('link', { name: /Entregados/ })).toHaveAttribute(
      'href',
      '/account/orders?tab=history&status=Delivered',
    );
    expect(screen.queryByText(/pedidos de prueba no cuentan/)).not.toBeInTheDocument();

    const latest = within(screen.getByRole('region', { name: 'Últimos pedidos' }));
    expect(await latest.findByRole('link', { name: /María Pérez García/ })).toHaveAttribute(
      'href',
      '/account/orders/ABCDEFGHJK',
    );
    const late = within(screen.getByRole('region', { name: 'Sin recoger' }));
    expect(await late.findByRole('link', { name: /Rosa Gómez Pérez/ })).toBeInTheDocument();
    const delayed = within(screen.getByRole('region', { name: 'Atascados' }));
    expect(await delayed.findByRole('link', { name: /Ernesto Suárez Vega/ })).toBeInTheDocument();
    expect(delayed.getByRole('link', { name: 'Ver todos los atascados' })).toHaveAttribute(
      'href',
      '/account/orders?status=Delayed',
    );
    expect(get).toHaveBeenCalledWith(
      '/management/orders',
      expect.objectContaining({ params: expect.objectContaining({ pageSize: 5 }) }),
    );
    expect(screen.queryByRole('region', { name: 'Por devolver' })).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it.each([
    ['Administrator', /Abre cada uno para devolver el dinero/],
    ['Manager', /Un administrador tiene que devolver el dinero/],
  ])('avisa de los cancelados con dinero por devolver (%s)', async (role, lead) => {
    const { container } = renderDashboard(
      { ...manager, role },
      {
        counts: [
          {
            status: 'Cancelled',
            ordersQuantity: 3,
            notCollectedQuantity: 0,
            delayedQuantity: 0,
            refundPendingQuantity: 1,
          },
        ],
        latest: [],
        notCollected: [],
        delayed: [],
        refunds: [
          {
            ...order('GHJKABCDEF', 'Cancelled', 'Alberto Díaz Martínez'),
            pendingRefund: { amount: 39, currencyId: 'USD' },
          },
        ],
      },
    );
    const refunds = within(await screen.findByRole('region', { name: 'Por devolver' }));
    expect(refunds.getByText(lead)).toBeInTheDocument();
    expect(refunds.getByText('Faltan por devolver 39 US$.')).toBeInTheDocument();
    expect(await screen.findByRole('link', { name: /^Por devolver 1$/ })).toHaveAttribute(
      'href',
      '/account/orders?tab=history&status=RefundPending',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('si hay un pedido de prueba a la vista, dice que no cuenta en las cifras', async () => {
    renderDashboard(manager, {
      counts: [],
      latest: [{ ...order('PQRSTUVWXY', 'Delivered', 'ClientTest'), isTest: true }],
      notCollected: [],
      delayed: [],
    });
    expect(
      await screen.findByText('Los pedidos de prueba no cuentan en estas cifras.'),
    ).toBeInTheDocument();
  });

  it('sin pedidos lo dice, y si falla avisa', async () => {
    const { unmount } = renderDashboard(manager, {
      counts: [],
      latest: [],
      notCollected: [],
      delayed: [],
    });
    expect(await screen.findByText('Todavía no hay pedidos.')).toBeInTheDocument();
    expect(await screen.findByText('No hay pedidos sin recoger.')).toBeInTheDocument();
    expect(await screen.findByText('No hay pedidos atascados.')).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    renderDashboard(manager, null);
    expect(await screen.findByText(/No hemos podido cargar el resumen/)).toBeInTheDocument();
  });

  it('un cliente no lo ve', async () => {
    renderDashboard({ ...manager, role: 'Customer' }, null);
    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
  });
});
