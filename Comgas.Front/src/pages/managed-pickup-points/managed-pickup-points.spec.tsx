import { fireEvent, screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { ManagedPickupPoint, ManagedPickupPoints } from '.';

const lajas = {
  pickupPointId: 'pp-1',
  code: 'CFG-LAJ',
  name: 'COMGAS Lajas',
  municipalityId: 'm-1',
  municipalityName: 'Lajas',
  provinceName: 'Cienfuegos',
  address: 'Dirección pendiente de confirmar, Lajas',
  directions: null,
  phone: null,
  openingHours: [
    { weekDay: 'Monday', opensAt: '08:00', closesAt: '16:00' },
    { weekDay: 'Thursday', opensAt: '08:00', closesAt: '16:00' },
  ],
  availableProductIds: ['p-2', 'p-3'],
  isProvisional: true,
  isActive: true,
  isMunicipalityActive: true,
  openOrdersQuantity: 2,
  rowVersion: 7,
};
const boyeros = {
  ...lajas,
  pickupPointId: 'pp-2',
  name: 'COMGAS Boyeros',
  municipalityName: 'Boyeros',
  provinceName: 'La Habana',
  address: 'Calle 100 # 5',
  phone: '+53 7 1234567',
  isProvisional: false,
  isActive: false,
  openOrdersQuantity: 0,
};
const product = (productId: string, slug: string, name: string, isActive: boolean) => ({
  productId,
  slug,
  name: { es: name, en: name },
  description: { es: name, en: name },
  type: 'Refill',
  price: { amount: 39, currencyId: 'USD' },
  isActive,
  rowVersion: 1,
});

const mockApi = ({
  role = 'Administrator',
  points = () => [lajas, boyeros],
}: { role?: string; points?: () => unknown[] } = {}) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url === '/management/pickup-points') return { data: points() };
    if (url === '/management/municipalities') {
      return {
        data: [
          {
            municipalityId: 'm-1',
            municipalityName: 'Lajas',
            provinceId: 'pr-1',
            provinceName: 'Cienfuegos',
            isActive: true,
            openPickupPointsQuantity: 1,
            contractsQuantity: 0,
          },
          {
            municipalityId: 'm-9',
            municipalityName: 'Viñales',
            provinceId: 'pr-9',
            provinceName: 'Pinar del Río',
            isActive: false,
            openPickupPointsQuantity: 0,
            contractsQuantity: 0,
          },
        ],
      };
    }
    if (url === '/management/products') {
      return {
        data: [
          product('p-2', 'recarga-10kg', 'Recarga de 10 kg', true),
          product('p-3', 'modulo-instalacion', 'Módulo de instalación', false),
        ],
      };
    }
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

const renderPage = (route = '/account/pickup-points') =>
  renderWithProviders(
    <Routes>
      <Route path="/account/pickup-points" element={<ManagedPickupPoints />} />
      <Route path="/account/pickup-points/new" element={<ManagedPickupPoint />} />
      <Route path="/account/pickup-points/:pickupPointId" element={<ManagedPickupPoint />} />
      <Route path="/account/dashboard" element={<p>Inicio del gestor</p>} />
    </Routes>,
    { route },
  );

const field = (name: RegExp) => screen.getByRole('textbox', { name });

describe('ManagedPickupPoints', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra cada punto con sus datos, su horario y si está abierto', async () => {
    mockApi();
    const { container } = renderPage();

    const [first, second] = await screen.findAllByRole('listitem');
    expect(within(first).getByText('Abierto')).toBeInTheDocument();
    expect(within(first).getByText('Datos provisionales')).toBeInTheDocument();
    expect(within(first).getByText(/Lunes y jueves.*08:00.*16:00/)).toBeInTheDocument();
    expect(within(first).getByText('2 pedidos abiertos')).toBeInTheDocument();
    expect(within(second).getByText('Cerrado')).toBeInTheDocument();
    expect(within(second).getByText('+53 7 1234567')).toBeInTheDocument();
    expect(within(second).queryByText('Datos provisionales')).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('se filtran por estado, con cuántos hay de cada uno', async () => {
    const user = userEvent.setup();
    mockApi();
    renderPage();

    const filter = await screen.findByRole('combobox', { name: /estado/i });
    expect(
      within(filter)
        .getAllByRole('option')
        .map(({ textContent }) => textContent),
    ).toEqual([
      expect.stringMatching(/\(2\)$/),
      expect.stringMatching(/\(1\)$/),
      expect.stringMatching(/\(1\)$/),
      expect.stringMatching(/\(1\)$/),
    ]);
    await user.selectOptions(filter, 'closed');
    expect(screen.getByText('COMGAS Boyeros')).toBeInTheDocument();
    expect(screen.queryByText('COMGAS Lajas')).not.toBeInTheDocument();
    await user.selectOptions(filter, 'provisional');
    expect(screen.getByText('COMGAS Lajas')).toBeInTheDocument();
    expect(screen.queryByText('COMGAS Boyeros')).not.toBeInTheDocument();
  });

  it('cierra un punto y abre otro, después de confirmarlo', async () => {
    const user = userEvent.setup();
    mockApi();
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: {} });
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Cerrar el punto COMGAS Lajas' }));
    expect(screen.getByText(/Tiene 2 pedidos abiertos, que siguen adelante/)).toBeInTheDocument();
    expect(put).not.toHaveBeenCalled();
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));
    await vi.waitFor(() =>
      expect(put).toHaveBeenLastCalledWith('/management/pickup-points/pp-1', {
        name: lajas.name,
        address: lajas.address,
        directions: null,
        phone: null,
        openingHours: lajas.openingHours,
        availableProductIds: ['p-2', 'p-3'],
        isProvisional: true,
        isActive: false,
        rowVersion: 7,
      }),
    );

    await user.click(await screen.findByRole('button', { name: 'Volver a abrir COMGAS Boyeros' }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));
    await vi.waitFor(() =>
      expect(put).toHaveBeenLastCalledWith(
        '/management/pickup-points/pp-2',
        expect.objectContaining({ isActive: true }),
      ),
    );
  });

  it.each([
    [409, /Otra persona cambió este punto antes/],
    [500, /No se ha podido guardar/],
  ])('avisa si no se cierra (%i)', async (status, text) => {
    const user = userEvent.setup();
    mockApi();
    vi.spyOn(apiClient, 'put').mockRejectedValue(new ApiError(status));
    renderPage();
    await user.click(await screen.findByRole('button', { name: 'Cerrar el punto COMGAS Lajas' }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));
    expect(await screen.findByText(text)).toBeInTheDocument();
  });

  it('edita los datos y el horario, y los da por confirmados', async () => {
    const user = userEvent.setup();
    mockApi();
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: {} });
    const { container } = renderPage();

    await user.click(await screen.findByRole('link', { name: 'Editar COMGAS Lajas' }));
    const confirmed = await screen.findByRole('checkbox', { name: 'Los datos están confirmados' });
    expect(confirmed).not.toBeChecked();
    expect(await axe(container)).toHaveNoViolations();

    // Sin la dirección real no se pueden confirmar.
    await user.click(confirmed);
    await user.click(screen.getByRole('button', { name: 'Guardar los cambios' }));
    expect(screen.getByText(/Escribe la dirección real/)).toBeInTheDocument();
    expect(put).not.toHaveBeenCalled();

    await user.clear(field(/Dirección/));
    await user.type(field(/Dirección/), 'Calle Real # 12');
    await user.type(field(/Cómo llegar/), 'Frente al parque');
    await user.type(field(/Teléfono/), '+53 43 123456');
    await user.click(screen.getByRole('checkbox', { name: 'Jueves' }));
    await user.click(screen.getByRole('checkbox', { name: 'Sábado' }));
    fireEvent.change(screen.getByLabelText('Sábado: abre a las'), { target: { value: '09:00' } });
    fireEvent.change(screen.getByLabelText('Sábado: cierra a las'), { target: { value: '12:30' } });
    await user.click(screen.getByRole('checkbox', { name: /Módulo/ }));
    await user.click(screen.getByRole('button', { name: 'Guardar los cambios' }));

    expect(await screen.findByText('COMGAS Lajas: guardado.')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/pickup-points/pp-1', {
      name: 'COMGAS Lajas',
      address: 'Calle Real # 12',
      directions: 'Frente al parque',
      phone: '+53 43 123456',
      openingHours: [
        { weekDay: 'Monday', opensAt: '08:00', closesAt: '16:00' },
        { weekDay: 'Saturday', opensAt: '09:00', closesAt: '12:30' },
      ],
      availableProductIds: ['p-2'],
      isProvisional: false,
      isActive: true,
      rowVersion: 7,
    });
  });

  it('avisa si otra persona cambió el punto mientras se editaba', async () => {
    const user = userEvent.setup();
    mockApi();
    vi.spyOn(apiClient, 'put').mockRejectedValue(new ApiError(409));
    renderPage('/account/pickup-points/pp-2');
    await user.click(await screen.findByRole('button', { name: 'Guardar los cambios' }));
    expect(await screen.findByText(/mientras lo editabas/)).toBeInTheDocument();
  });

  it('añade un punto, con todos sus datos obligatorios', async () => {
    const user = userEvent.setup();
    mockApi();
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: {} });
    renderPage('/account/pickup-points/new');

    const create = await screen.findByRole('button', { name: 'Crear el punto' });
    await user.click(screen.getByRole('checkbox', { name: /Recarga/ }));
    await user.click(screen.getByRole('checkbox', { name: /Módulo/ }));
    await user.type(field(/Teléfono/), 'llámame');
    await user.click(create);
    for (const text of [
      'Elige un municipio.',
      'Escribe el nombre del punto.',
      'Escribe la dirección.',
      /Escribe un teléfono válido/,
      'Marca al menos un día.',
      'Marca al menos un producto.',
    ]) {
      expect(screen.getByText(text)).toBeInTheDocument();
    }

    expect(screen.queryByRole('option', { name: /Viñales/ })).not.toBeInTheDocument();
    await user.selectOptions(screen.getByRole('combobox', { name: /Municipio/ }), 'm-1');
    await user.type(field(/Nombre/), 'COMGAS Centro');
    await user.type(field(/Dirección/), 'Calle Nueva # 1');
    await user.clear(field(/Teléfono/));
    await user.click(screen.getByRole('checkbox', { name: /Recarga/ }));
    await user.click(screen.getByRole('checkbox', { name: 'Martes' }));
    fireEvent.change(screen.getByLabelText('Martes: cierra a las'), { target: { value: '07:00' } });
    await user.click(create);
    expect(screen.getByText(/la hora de cierre tiene que ser posterior/)).toBeInTheDocument();
    expect(post).not.toHaveBeenCalled();
    fireEvent.change(screen.getByLabelText('Martes: cierra a las'), { target: { value: '15:00' } });
    await user.click(create);

    expect(await screen.findByText('COMGAS Centro: guardado.')).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/management/pickup-points', {
      municipalityId: 'm-1',
      name: 'COMGAS Centro',
      address: 'Calle Nueva # 1',
      directions: null,
      phone: null,
      openingHours: [{ weekDay: 'Tuesday', opensAt: '08:00', closesAt: '15:00' }],
      availableProductIds: ['p-2'],
      isProvisional: true,
    });
  });

  it('avisa si no se pueden cargar o si el punto no existe', async () => {
    mockApi();
    const { unmount } = renderPage('/account/pickup-points/otro');
    expect(await screen.findByText('Este punto de entrega no existe.')).toBeInTheDocument();
    unmount();

    vi.restoreAllMocks();
    mockApi({
      points: () => {
        throw new ApiError(500);
      },
    });
    renderPage();
    expect(await screen.findByRole('alert')).toHaveTextContent('No se han podido cargar');
  });

  it('avisa de un punto abierto en un municipio sin servicio', async () => {
    mockApi({ points: () => [{ ...lajas, isMunicipalityActive: false }] });
    renderPage();
    expect(await screen.findByText('Municipio sin servicio')).toBeInTheDocument();
  });

  it('trae elegido el municipio al que se acaba de dar servicio', async () => {
    mockApi();
    renderPage('/account/pickup-points/new?municipality=m-1');
    expect(await screen.findByRole('combobox', { name: /Municipio/ })).toHaveValue('m-1');
  });

  it('un gestor ve los suyos y sus pedidos, sin poder cambiarlos', async () => {
    mockApi({ role: 'Manager' });
    const { container } = renderPage();
    expect(await screen.findByRole('heading', { name: 'Mis puntos de entrega' })).toBeVisible();
    expect(
      await screen.findByRole('link', { name: 'Ver los pedidos de COMGAS Lajas' }),
    ).toHaveAttribute('href', '/account/orders?point=pp-1');
    expect(screen.getByText('COMGAS Boyeros')).toBeInTheDocument();
    expect(screen.queryByRole('link', { name: /Editar|Añadir/ })).not.toBeInTheDocument();
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
    expect(screen.queryByRole('combobox')).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('avisa al gestor que todavía no tiene puntos', async () => {
    mockApi({ role: 'Manager', points: () => [] });
    renderPage();
    expect(
      await screen.findByText(/Todavía no tienes ningún punto de entrega/),
    ).toBeInTheDocument();
  });

  it('un gestor no entra en la ficha: va a su inicio', async () => {
    const get = mockApi({ role: 'Manager' });
    renderPage('/account/pickup-points/new');
    expect(await screen.findByText('Inicio del gestor')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith('/management/municipalities');
  });
});
