import { screen, within } from '@testing-library/react';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { lastDays } from 'libs/date-range';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { StaffDashboard } from './staff-dashboard';

const director = {
  userId: 'u-1',
  email: 'direccion@comgas.example',
  fullName: 'Una Directora',
  role: 'AdministrativeDirector',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

const quota = (point: number, availableQuantity: number | null, isPickupPointActive = true) => ({
  pickupPointId: `pp-${point}`,
  pickupPointName: `COMGAS ${point}`,
  provinceName: 'Cienfuegos',
  isPickupPointActive,
  productId: 'p-1',
  productName: { es: 'Recarga', en: 'Refill' },
  availableQuantity,
  awaitingPaymentQuantity: 0,
  soldQuantity: 0,
  rowVersion: null,
});

const sale = {
  pickupPointId: 'pp-1',
  pickupPointName: 'COMGAS Cruces',
  provinceName: 'Cienfuegos',
  ordersQuantity: 2,
  amount: { amount: 249, currencyId: 'USD' },
  products: [],
};

const renderHome = (data: { quotas: unknown[]; sales: unknown[] } | null) => {
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url === '/accounts/me') return { data: director };
    if (!data) throw new ApiError(500);
    if (url === '/management/sales-quotas') return { data: data.quotas };
    if (url === '/management/sales') return { data: data.sales };
    if (url === '/management/orders/status-counts') return { data: [] };
    return { data: { pageIndex: 0, totalCount: 0, totalPages: 0, items: [] } };
  });
  return renderWithProviders(<StaffDashboard />, { route: '/account/dashboard' });
};

afterEach(() => vi.restoreAllMocks());

describe('DirectorDashboard', () => {
  it('resume las ventas y dice en qué puntos abiertos falta cupo', async () => {
    const { container } = renderHome({
      quotas: [
        ...[1, 2, 3, 4, 5, 6, 7].map((point) => quota(point, point % 2 ? 0 : null)),
        quota(8, 10),
        quota(9, 0, false),
      ],
      sales: [sale],
    });

    expect(await screen.findByRole('heading', { level: 1, name: 'Hola, Una' })).toBeInTheDocument();
    const sales = within(screen.getByRole('region', { name: 'Ventas' }));
    expect(
      await sales.findByRole('link', { name: /Últimos 30 días.*249.*2 pedidos/ }),
    ).toHaveAttribute('href', `/account/sales?from=${lastDays(30).from}&to=${lastDays(30).to}`);
    expect(sales.getByText('COMGAS Cruces')).toBeInTheDocument();

    const quotas = within(screen.getByRole('region', { name: 'Falta cupo' }));
    expect(await quotas.findByRole('link', { name: 'COMGAS 1' })).toHaveAttribute(
      'href',
      '/account/quotas?point=pp-1',
    );
    expect(quotas.getAllByText('Recarga')).toHaveLength(5);
    expect(quotas.getByRole('link', { name: /falta en 2 puntos más/ })).toBeInTheDocument();
    expect(await screen.findByText('Todavía no hay pedidos.')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Entregar un pedido' })).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('dice si no falta nada', async () => {
    renderHome({ quotas: [quota(1, 5)], sales: [] });
    expect(await screen.findByText(/Todos los puntos abiertos tienen/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ver todos los cupos' })).toBeInTheDocument();
  });

  it('avisa si no se cargan las ventas o los cupos', async () => {
    renderHome(null);
    expect(await screen.findByText(/No hemos podido cargar las ventas/)).toBeInTheDocument();
    expect(await screen.findByText(/No hemos podido cargar los cupos/)).toBeInTheDocument();
  });
});
