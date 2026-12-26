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
  name: { es: 'Recarga de 10 kg', en: '10 kg refill' },
  description: { es: 'Gas para tu cilindro.', en: 'Gas for your cylinder.' },
  type: 'Refill',
  price: usd(39),
  isActive: true,
  rowVersion: 4,
};
const kit = {
  productId: 'p-3',
  slug: 'modulo-instalacion',
  name: { es: 'Módulo de instalación', en: 'Installation kit' },
  description: { es: 'Regulador y manguera.', en: 'Regulator and hose.' },
  type: 'InstallationModule',
  price: usd(20),
  isActive: false,
  rowVersion: 1,
};

const change = {
  productChangeId: 'c-1',
  productName: { es: 'Recarga de 10 kg', en: '10 kg refill' },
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

  it('se filtran los que están en venta y los que no', async () => {
    const user = userEvent.setup();
    mockApi();
    renderPage();

    const filter = await screen.findByRole('combobox', { name: /estado/i });
    await user.selectOptions(filter, 'No se vende (1)');
    expect(screen.getByText('1 producto')).toBeInTheDocument();
    expect(screen.queryByText('Recarga de 10 kg')).not.toBeInTheDocument();
    await user.selectOptions(filter, 'En venta (1)');
    expect(screen.getByText('Recarga de 10 kg')).toBeInTheDocument();
    await user.selectOptions(filter, 'Todos los estados (2)');
    expect(screen.getByText('2 productos')).toBeInTheDocument();
  });

  it('añade un producto, y si falla lo explica sin perder lo escrito', async () => {
    const user = userEvent.setup();
    mockApi();
    const post = vi.spyOn(apiClient, 'post').mockRejectedValueOnce(new ApiError(500));
    const { container } = renderPage();

    await user.click(await screen.findByRole('button', { name: 'Añadir un producto' }));
    await user.type(screen.getByRole('textbox', { name: /^Nombre(?! en)/ }), ' Manguera ');
    await user.type(screen.getByRole('textbox', { name: /^Descripción(?! en)/ }), 'Dos metros.');
    await user.type(screen.getByRole('textbox', { name: /^Nombre en inglés/ }), 'Hose');
    await user.type(screen.getByRole('textbox', { name: /^Descripción en inglés/ }), 'Two metres.');
    await user.type(screen.getByRole('textbox', { name: /^Precio/ }), 'gratis');
    const submit = screen.getByRole('button', { name: 'Añadir el producto' });
    await user.click(submit);
    expect(screen.getByText(/Escribe un precio entre/)).toBeInTheDocument();
    expect(post).not.toHaveBeenCalled();
    expect(await axe(container)).toHaveNoViolations();

    await user.clear(screen.getByRole('textbox', { name: /^Precio/ }));
    await user.type(screen.getByRole('textbox', { name: /^Precio/ }), '8,50');
    await user.click(submit);
    expect(await screen.findByText(/No se ha podido guardar/)).toBeInTheDocument();
    post.mockResolvedValue({ data: {} });
    await user.click(submit);

    expect(await screen.findByText('Manguera: producto añadido.')).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith('/management/products', {
      name: 'Manguera',
      description: 'Dos metros.',
      nameEnglish: 'Hose',
      descriptionEnglish: 'Two metres.',
      type: 'InstallationModule',
      price: 8.5,
    });
  });

  it('corrige el nombre y la descripción, y avisa si otra persona lo cambió antes', async () => {
    const user = userEvent.setup();
    mockApi();
    const put = vi.spyOn(apiClient, 'put').mockRejectedValueOnce(new ApiError(409));
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Editar: Recarga de 10 kg' }));
    const name = screen.getByRole('textbox', { name: /^Nombre(?! en)/ });
    await user.clear(name);
    await user.type(name, 'Recarga{Enter}');
    expect(await screen.findByText(/Otra persona cambió este producto/)).toBeInTheDocument();
    put.mockResolvedValue({ data: {} });
    await user.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(await screen.findByText('Guardado.')).toBeInTheDocument();
    expect(put).toHaveBeenLastCalledWith('/management/products/p-2/texts', {
      name: 'Recarga',
      description: 'Gas para tu cilindro.',
      nameEnglish: '10 kg refill',
      descriptionEnglish: 'Gas for your cylinder.',
      rowVersion: 4,
    });
  });

  it('elimina un producto después de confirmarlo', async () => {
    const user = userEvent.setup();
    const products = [refill, kit];
    mockApi({ products: () => [...products] });
    const remove = vi.spyOn(apiClient, 'delete').mockRejectedValueOnce(new ApiError(500));
    renderPage();

    const ask = { name: 'Eliminar: Recarga de 10 kg' };
    await user.click(await screen.findByRole('button', ask));
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(remove).not.toHaveBeenCalled();
    await user.click(screen.getByRole('button', ask));
    await user.click(screen.getByRole('button', { name: 'Eliminar' }));
    expect(await screen.findByText(/No se ha podido guardar/)).toBeInTheDocument();
    remove.mockImplementation(async () => {
      products.shift();
      return { data: undefined };
    });
    await user.click(screen.getByRole('button', { name: 'Eliminar' }));

    expect(await screen.findByText('Recarga de 10 kg: producto eliminado.')).toBeInTheDocument();
    expect(remove).toHaveBeenLastCalledWith('/management/products/p-2');
    expect(await screen.findByText('1 producto')).toBeInTheDocument();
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
