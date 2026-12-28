import { fireEvent, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { addDays, lastDays, mondayOf } from 'libs/date-range';
import { todayInCuba } from 'libs/format';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { PickupPointSales, SalesQuotas, SalesStatistics } from '.';

const cylinder = { es: 'Cilindro nuevo', en: 'New cylinder' };
const refill = { es: 'Recarga', en: 'Refill' };

const quota = {
  pickupPointId: 'pp-1',
  pickupPointName: 'COMGAS Cruces',
  provinceName: 'Cienfuegos',
  isPickupPointActive: true,
  productId: 'p-1',
  productName: cylinder,
  availableQuantity: 40 as number | null,
  awaitingPaymentQuantity: 3,
  soldQuantity: 10,
  rowVersion: 7 as number | null,
};
const quotas = [
  quota,
  { ...quota, productId: 'p-2', productName: refill, availableQuantity: 0 },
  {
    ...quota,
    pickupPointId: 'pp-2',
    pickupPointName: 'COMGAS Trinidad',
    isPickupPointActive: false,
    availableQuantity: null,
    rowVersion: null,
  },
];

const change = {
  salesQuotaChangeId: 'c-1',
  pickupPointName: 'COMGAS Cruces',
  productName: refill,
  changedAt: '2026-12-22T14:00:00Z',
  authorName: null as string | null,
  quantityFrom: null as number | null,
  quantityTo: 25,
};

const pointSales = {
  pickupPointId: 'pp-1',
  pickupPointName: 'COMGAS Cruces',
  provinceName: 'Cienfuegos',
  ordersQuantity: 2,
  amount: { amount: 249, currencyId: 'USD' },
  products: [
    { productId: 'p-1', productName: cylinder, quantity: 2 },
    { productId: 'p-2', productName: refill, quantity: 1 },
  ],
};

const mockApi = (respond: (url: string, config?: unknown) => unknown, role?: string) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: unknown) => ({
    data:
      url === '/accounts/me'
        ? {
            userId: 'u-1',
            email: 'direccion@comgas.example',
            fullName: 'Una Directora',
            role: role ?? 'AdministrativeDirector',
            isTwoFactorEnabled: false,
            twoFactorSetupRequired: false,
            languageCode: 'es',
            isEmailConfirmed: true,
          }
        : respond(url, config),
  }));

const mockQuotas = (items: () => unknown[] = () => quotas, changes: unknown[] = []) =>
  mockApi((url) => (url.endsWith('/changes') ? changes : items()));

const renderAt = (route: string) =>
  renderWithProviders(
    <Routes>
      <Route path="/account/quotas" element={<SalesQuotas />} />
      <Route path="/account/sales" element={<PickupPointSales />} />
      <Route path="/account/sales/statistics" element={<SalesStatistics />} />
      <Route path="/account/dashboard" element={<p>Inicio del gestor</p>} />
    </Routes>,
    { route },
  );

/** La tarjeta de un punto: su elemento de la lista. */
const card = async (name: string) =>
  (await screen.findByRole('heading', { level: 2, name })).closest('li')!;

const fail = () => {
  throw new ApiError(500);
};

afterEach(() => vi.restoreAllMocks());

describe('SalesQuotas', () => {
  it('muestra lo que queda en cada punto y quién lo cambió', async () => {
    mockQuotas(undefined, [
      { ...change, salesQuotaChangeId: 'c-2', authorName: 'Una Directora', quantityFrom: 25 },
      change,
    ]);
    const { container } = renderAt('/account/quotas');

    const cruces = within(await card('COMGAS Cruces'));
    expect(cruces.getByText('40')).toBeInTheDocument();
    expect(cruces.getByText('Agotado')).toBeInTheDocument();
    const trinidad = within(await card('COMGAS Trinidad'));
    expect(trinidad.getByText('Sin cupo')).toBeInTheDocument();
    expect(trinidad.getByText('Cienfuegos · Punto cerrado')).toBeInTheDocument();
    const log = within(screen.getByRole('region', { name: 'Registro de cambios' }));
    expect((await log.findByText(/de 25 a 25/)).closest('li')).toHaveTextContent(
      /2026.* · Una Directora/,
    );
    expect(log.getByText(/primer cupo, 25/)).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('se filtra por punto y por lo agotado', async () => {
    const user = userEvent.setup();
    mockQuotas(() => quotas.filter(({ availableQuantity }) => availableQuantity !== null));
    renderAt('/account/quotas?point=pp-1');

    expect(await screen.findByRole('heading', { level: 3, name: 'Recarga' })).toBeInTheDocument();
    await user.selectOptions(
      screen.getByRole('combobox', { name: 'Estado' }),
      'Agotado o sin cupo',
    );
    expect(screen.queryByRole('heading', { level: 3, name: 'Cilindro nuevo' })).toBeNull();
    expect(screen.getByRole('heading', { level: 3, name: 'Recarga' })).toBeInTheDocument();
  });

  it('dice si no hay nada agotado', async () => {
    const user = userEvent.setup();
    mockQuotas(() => [quota]);
    renderAt('/account/quotas');
    await user.selectOptions(
      await screen.findByRole('combobox', { name: 'Estado' }),
      'Agotado o sin cupo',
    );
    expect(screen.getByText('No hay nada agotado ni sin cupo.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Quitar los filtros' }));
    expect(screen.getByRole('status')).toHaveTextContent('1 punto');
  });

  it('cambia un cupo, y si alguien compró antes lo dice sin perder el formulario', async () => {
    const user = userEvent.setup();
    let current = quota;
    mockQuotas(() => [current]);
    const put = vi.spyOn(apiClient, 'put').mockImplementationOnce(async () => {
      current = { ...quota, availableQuantity: 39, rowVersion: 8 };
      throw new ApiError(409);
    });
    const { container } = renderAt('/account/quotas');

    const open = { name: 'Cambiar el cupo de Cilindro nuevo en COMGAS Cruces' };
    await user.click(await screen.findByRole('button', open));
    const field = screen.getByRole('textbox', { name: /Unidades que quedan/ });
    expect(field).toHaveValue('40');
    for (const text of ['', '-1', '2,5', '100001', 'muchas']) {
      await user.clear(field);
      await user.type(field, `${text}{Enter}`);
      expect(screen.getByText(/Escribe un número entero/)).toBeInTheDocument();
    }
    expect(put).not.toHaveBeenCalled();
    expect(await axe(container)).toHaveNoViolations();

    await user.clear(field);
    await user.type(field, '60{Enter}');
    expect(await screen.findByText(/Alguien ha comprado/)).toBeInTheDocument();
    expect(await screen.findByText('39')).toBeInTheDocument();
    put.mockResolvedValue({ data: undefined });
    await user.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(
      await screen.findByText('Cilindro nuevo en COMGAS Cruces: cupo guardado.'),
    ).toBeInTheDocument();
    expect(put).toHaveBeenLastCalledWith('/management/sales-quotas/pp-1/p-1', {
      availableQuantity: 60,
      backOnSaleOn: null,
      rowVersion: 8,
    });
    expect(screen.getByRole('button', open)).toBeInTheDocument();
  });

  it('de lo agotado se dice cuándo vuelve, y el formulario solo lo pide con 0 unidades', async () => {
    const user = userEvent.setup();
    const soldOut = { ...quota, availableQuantity: 0, backOnSaleOn: '2027-01-05' };
    mockQuotas(() => [soldOut], [{ ...change, quantityTo: 0, backOnSaleOn: '2027-01-05' }]);
    const put = vi
      .spyOn(apiClient, 'put')
      .mockRejectedValueOnce(new ApiError(400, { code: 'InvalidBackOnSaleDate' }))
      .mockResolvedValue({ data: undefined });
    const { container } = renderAt('/account/quotas');

    expect(await screen.findByText('Vuelve el 5 ene 2027')).toBeInTheDocument();
    expect(await screen.findByText(/primer cupo, 0 · Vuelve el 5 ene 2027/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /^Cambiar el cupo/ }));
    const date = screen.getByLabelText(/Vuelve a la venta el/);
    expect(date).toHaveValue('2027-01-05');
    expect(await axe(container)).toHaveNoViolations();

    fireEvent.change(date, { target: { value: '2020-01-01' } });
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findByText(/Elige un día entre hoy/)).toBeInTheDocument();
    expect(screen.queryByText(/No hemos podido guardar/)).not.toBeInTheDocument();
    fireEvent.change(date, { target: { value: '2027-01-09' } });
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findByText(/cupo guardado/)).toBeInTheDocument();
    expect(put).toHaveBeenLastCalledWith('/management/sales-quotas/pp-1/p-1', {
      availableQuantity: 0,
      backOnSaleOn: '2027-01-09',
      rowVersion: 7,
    });

    await user.click(screen.getByRole('button', { name: /^Cambiar el cupo/ }));
    const units = screen.getByRole('textbox', { name: /Unidades/ });
    await user.clear(units);
    await user.type(units, '20');
    expect(screen.queryByLabelText(/Vuelve a la venta el/)).not.toBeInTheDocument();
  });

  it('pone el primer cupo, y avisa si falla', async () => {
    const user = userEvent.setup();
    mockQuotas(() => [quotas[2]]);
    const put = vi.spyOn(apiClient, 'put').mockRejectedValue(new ApiError(500));
    renderAt('/account/quotas');

    await user.click(await screen.findByRole('button', { name: /^Cambiar el cupo/ }));
    await user.type(screen.getByRole('textbox', { name: /Unidades/ }), '5{Enter}');
    expect(await screen.findByText(/No hemos podido guardar/)).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/sales-quotas/pp-2/p-1', {
      availableQuantity: 5,
      backOnSaleOn: null,
      rowVersion: null,
    });
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
  });

  it('avisa si no se cargan o no hay productos, y un gestor no entra', async () => {
    mockApi(fail);
    const failed = renderAt('/account/quotas');
    expect(await screen.findByText(/No hemos podido cargar los cupos/)).toBeInTheDocument();
    failed.unmount();
    vi.restoreAllMocks();

    mockQuotas(() => []);
    const empty = renderAt('/account/quotas');
    expect(await screen.findByText(/No hay productos en venta/)).toBeInTheDocument();
    empty.unmount();
    vi.restoreAllMocks();

    const get = mockApi(() => [], 'Manager');
    renderAt('/account/quotas');
    expect(await screen.findByText('Inicio del gestor')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith('/management/sales-quotas');
  });
});

describe('PickupPointSales', () => {
  it('suma lo vendido, por punto y entre dos fechas, y lleva a sus pedidos', async () => {
    const get = mockApi(() => [
      pointSales,
      {
        ...pointSales,
        pickupPointId: 'pp-2',
        pickupPointName: 'COMGAS Trinidad',
        ordersQuantity: 1,
        amount: { amount: 39, currencyId: 'USD' },
        products: [{ productId: 'p-2', productName: refill, quantity: 1 }],
      },
    ]);
    const { container } = renderAt('/account/sales');

    await card('COMGAS Cruces');
    expect(screen.getByText('Importe').parentElement).toHaveTextContent(/288.US\$/);
    expect(screen.getByText('Pedidos').parentElement).toHaveTextContent('3');
    expect(screen.getByRole('status')).toHaveTextContent('2 puntos');
    expect(await card('COMGAS Trinidad')).toHaveTextContent('1 pedido');
    expect(screen.getByText(/^2 × Cilindro nuevo/)).toBeInTheDocument();
    expect(
      screen.getByRole('link', { name: 'Ver los pedidos abiertos de COMGAS Cruces' }),
    ).toHaveAttribute('href', '/account/orders?point=pp-1');
    expect(screen.getByRole('link', { name: 'Ver el historial de COMGAS Cruces' })).toHaveAttribute(
      'href',
      '/account/orders?tab=history&point=pp-1',
    );
    expect(await axe(container)).toHaveNoViolations();

    expect(get).toHaveBeenLastCalledWith('/management/sales', { params: lastDays(30) });
    fireEvent.change(screen.getByLabelText('Fecha de inicio'), { target: { value: '2026-01-15' } });
    fireEvent.change(screen.getByLabelText('Fecha de fin'), { target: { value: '2026-02-20' } });
    await card('COMGAS Cruces');
    expect(get).toHaveBeenLastCalledWith('/management/sales', {
      params: { from: '2026-01-15', to: '2026-02-20' },
    });
  });

  it('dice si no hay ventas o no se cargan', async () => {
    mockApi(() => []);
    const { unmount } = renderAt('/account/sales');
    expect(await screen.findByText('No hay ventas en este periodo.')).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    mockApi(fail);
    renderAt('/account/sales');
    expect(await screen.findByText(/No hemos podido cargar las ventas/)).toBeInTheDocument();
  });
});

describe('SalesStatistics', () => {
  const figures = (ordersQuantity: number, unitsQuantity: number, amount: number) => ({
    ordersQuantity,
    unitsQuantity,
    amount: { amount, currencyId: 'USD' },
  });
  const statistics = {
    unit: 'Week',
    periods: [
      { startsOn: '2027-01-04', figures: figures(0, 0, 0) },
      { startsOn: '2027-01-11', figures: figures(3, 6, 300) },
    ],
    total: figures(3, 6, 300),
    previous: figures(4, 0, 200),
    products: [
      { productId: 'p-1', productName: cylinder, quantity: 6, previousQuantity: 2 },
      { productId: 'p-2', productName: refill, quantity: 0, previousQuantity: 1 },
    ],
  };
  const mockStatistics = (respond: () => unknown = () => statistics) =>
    mockApi((url) =>
      url === '/management/orders/pickup-points'
        ? [{ pickupPointId: 'pp-1', name: 'COMGAS Cruces' }]
        : respond(),
    );

  it('enseña la evolución, la comparación y el reparto por producto', async () => {
    const user = userEvent.setup();
    let unit = 'Week';
    const get = mockStatistics(() => ({ ...statistics, unit }));
    const today = todayInCuba();
    const { container } = renderAt('/account/sales/statistics?point=pp-1&from=ayer');

    const totals = within((await screen.findAllByRole('list'))[0]);
    expect(totals.getByText(/^\+50\s%/)).toHaveTextContent(/antes, 200/);
    expect(totals.getByText(/^-25\s%/)).toHaveTextContent('antes, 4');
    expect(totals.getByText('Sin ventas en el periodo anterior')).toBeInTheDocument();
    const now = screen.getByRole('row', { name: /Del 11 ene \(en curso\)/ });
    expect(
      within(now)
        .getAllByRole('cell')
        .map((cell) => cell.textContent),
    ).toEqual([expect.stringMatching(/^300/), '3', '6']);
    expect(screen.getByRole('row', { name: /^Recarga/ })).toHaveTextContent('Recarga01');
    expect(get).toHaveBeenCalledWith('/management/sales/statistics', {
      params: { from: addDays(mondayOf(today), -77), to: today, pickupPointId: 'pp-1' },
    });
    expect(await axe(container)).toHaveNoViolations();

    await user.selectOptions(screen.getByRole('combobox', { name: 'Ver en las barras' }), 'units');
    unit = 'Month';
    fireEvent.change(screen.getByLabelText('Fecha de inicio'), { target: { value: '2025-01-01' } });
    expect(await screen.findByRole('row', { name: /Enero de 2027 \(en curso\)/ })).toBeVisible();
    unit = 'Day';
    fireEvent.change(screen.getByLabelText('Fecha de fin'), { target: { value: '2025-01-20' } });
    // Ya terminado: ninguno está en curso.
    expect(await screen.findByRole('row', { name: /^11 ene/ })).not.toHaveTextContent('en curso');
    await user.selectOptions(screen.getByRole('combobox', { name: 'Punto de entrega' }), '');
    await vi.waitFor(() =>
      expect(get).toHaveBeenCalledWith('/management/sales/statistics', {
        params: { from: '2025-01-01', to: '2025-01-20', pickupPointId: undefined },
      }),
    );
  });

  it('dice si no hay ventas o no se cargan', async () => {
    mockStatistics(() => ({ ...statistics, products: [] }));
    const { unmount } = renderAt('/account/sales/statistics');
    expect(await screen.findByText('No hay ventas en este periodo.')).toBeInTheDocument();
    unmount();
    vi.restoreAllMocks();

    mockStatistics(fail);
    renderAt('/account/sales/statistics');
    expect(await screen.findByText(/No hemos podido cargar las estad/)).toBeInTheDocument();
  });
});
