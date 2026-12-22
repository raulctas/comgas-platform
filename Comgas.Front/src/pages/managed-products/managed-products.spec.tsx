import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { ManagedProducts } from '.';

const usd = (amount: number) => ({ amount, currencyId: 'USD' });

const refill = {
  productId: 'p-2',
  slug: 'recarga-10kg',
  name: 'Recarga',
  price: usd(39),
  isActive: true,
  rowVersion: 4,
};
const kit = {
  productId: 'p-3',
  slug: 'modulo-instalacion',
  name: 'Módulo',
  price: usd(20),
  isActive: false,
  rowVersion: 1,
};

const change = {
  productChangeId: 'c-1',
  productSlug: 'recarga-10kg',
  changedAt: '2026-12-22T14:00:00Z',
  authorName: 'Una Administradora',
  priceFrom: usd(35),
  priceTo: usd(39),
  isActiveTo: null,
};

const mockApi = ({
  role = 'Administrator',
  products = () => [refill, kit],
  changes = () => [],
}: {
  role?: string;
  products?: () => unknown[];
  changes?: () => unknown[];
} = {}) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url === '/management/products') return { data: products() };
    if (url === '/management/products/changes') return { data: changes() };
    return {
      data: {
        userId: 'u-1',
        email: 'admin@comgas.example',
        fullName: 'Una Administradora',
        role,
        isTwoFactorEnabled: false,
        twoFactorSetupRequired: false,
        languageCode: 'es',
        isEmailConfirmed: true,
      },
    };
  });

const renderPage = () =>
  renderWithProviders(
    <Routes>
      <Route path="/account/products" element={<ManagedProducts />} />
      <Route path="/account/dashboard" element={<p>Inicio del gestor</p>} />
    </Routes>,
    { route: '/account/products' },
  );

const priceButton = () => screen.findByRole('button', { name: /^Cambiar el precio de Recarga/ });

describe('ManagedProducts', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra cada producto, su precio, si se vende y el registro de cambios', async () => {
    mockApi({
      changes: () => [
        { ...change, productChangeId: 'c-3', priceFrom: null, priceTo: null, isActiveTo: true },
        {
          ...change,
          productChangeId: 'c-2',
          authorName: null,
          priceFrom: null,
          priceTo: null,
          isActiveTo: false,
        },
        change,
      ],
    });
    const { container } = renderPage();

    expect(await screen.findByText(/^39.US\$$/)).toBeInTheDocument();
    expect(screen.getByText('En venta')).toBeInTheDocument();
    expect(screen.getByText('No se vende')).toBeInTheDocument();
    const log = within(screen.getByRole('region', { name: 'Registro de cambios' }));
    expect(await log.findByText(/de 35.US\$ a 39.US\$/)).toBeInTheDocument();
    expect(log.getByText(/dejó de venderse/)).toBeInTheDocument();
    expect(log.getByText(/volvió a venderse/)).toBeInTheDocument();
    expect(log.getAllByText(/22 dic 2026.* · Una Administradora/)).toHaveLength(2);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('cambia el precio después de confirmarlo', async () => {
    const user = userEvent.setup();
    let price = 39;
    mockApi({ products: () => [{ ...refill, price: usd(price) }] });
    const put = vi.spyOn(apiClient, 'put').mockImplementation(async () => {
      price = 42.5;
      return { data: {} };
    });
    renderPage();

    await user.click(await priceButton());
    await user.type(screen.getByRole('textbox', { name: /Precio nuevo/ }), '42,50{Enter}');
    expect(screen.getByText(/pasará de 39.US\$ a 42,50.US\$/)).toBeInTheDocument();
    expect(put).not.toHaveBeenCalled();
    await user.click(screen.getByRole('button', { name: 'Confirmar el cambio' }));

    expect(await screen.findByText('Guardado.')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/products/p-2', {
      price: 42.5,
      isActive: true,
      rowVersion: 4,
    });
    expect(await screen.findByText(/^42,50.US\$$/)).toBeInTheDocument();
  });

  it('no acepta un precio dudoso, fuera de los límites o igual', async () => {
    const user = userEvent.setup();
    mockApi();
    const put = vi.spyOn(apiClient, 'put');
    renderPage();

    await user.click(await priceButton());
    const field = screen.getByRole('textbox', { name: /Precio nuevo/ });
    for (const text of ['1.000', '0', '10001', '-5', 'gratis']) {
      await user.clear(field);
      await user.type(field, `${text}{Enter}`);
      expect(screen.getByText(/Escribe un precio entre/)).toBeInTheDocument();
    }
    await user.clear(field);
    await user.type(field, '39.00{Enter}');
    expect(screen.getByText('Ese es el precio que ya tiene.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(await priceButton()).toBeInTheDocument();
    expect(put).not.toHaveBeenCalled();
  });

  it('deja de vender un producto y vuelve a venderlo', async () => {
    const user = userEvent.setup();
    mockApi();
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: {} });
    renderPage();

    await user.click(await screen.findByRole('button', { name: /^Dejar de vender Recarga/ }));
    expect(screen.getByText(/dejará de verse en la web/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Confirmar el cambio' }));
    await screen.findByText('Guardado.');
    expect(put).toHaveBeenLastCalledWith('/management/products/p-2', {
      price: 39,
      isActive: false,
      rowVersion: 4,
    });

    await user.click(screen.getByRole('button', { name: /^Volver a vender/ }));
    expect(screen.getByText(/volverá a verse en la web/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Confirmar el cambio' }));
    await vi.waitFor(() =>
      expect(put).toHaveBeenLastCalledWith('/management/products/p-3', {
        price: 20,
        isActive: true,
        rowVersion: 1,
      }),
    );
  });

  it.each([
    [409, /Otra persona cambió este producto antes/],
    [500, /No se ha podido guardar/],
  ])('avisa si no se guarda (%i)', async (status, text) => {
    const user = userEvent.setup();
    mockApi();
    vi.spyOn(apiClient, 'put').mockRejectedValue(new ApiError(status));
    renderPage();

    await user.click(await screen.findByRole('button', { name: /^Dejar de vender Recarga/ }));
    await user.click(screen.getByRole('button', { name: 'Confirmar el cambio' }));
    expect(await screen.findByText(text)).toBeInTheDocument();
  });

  it('avisa si no se pueden cargar', async () => {
    mockApi({
      products: () => {
        throw new ApiError(500);
      },
    });
    renderPage();
    expect(await screen.findByRole('alert')).toHaveTextContent('No se han podido cargar');
  });

  it('un gestor no entra: va a su inicio', async () => {
    const get = mockApi({ role: 'Manager' });
    renderPage();
    expect(await screen.findByText('Inicio del gestor')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith('/management/products');
  });
});
