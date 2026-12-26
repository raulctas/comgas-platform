import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { ManagedMunicipalities } from '.';

const municipality = (
  municipalityId: string,
  municipalityName: string,
  isActive: boolean,
  openPickupPointsQuantity = 0,
  contractsQuantity = 0,
) => ({
  municipalityId,
  municipalityName,
  provinceId: municipalityId.startsWith('c') ? 'cienfuegos' : 'pinar',
  provinceName: municipalityId.startsWith('c') ? 'Cienfuegos' : 'Pinar del Río',
  isActive,
  openPickupPointsQuantity,
  contractsQuantity,
});

const mockApi = ({ role = 'Administrator', fails = false } = {}) => {
  const data = [
    municipality('c-1', 'Cruces', true, 1, 3),
    municipality('c-2', 'Lajas', true),
    municipality('c-3', 'Rodas', false, 1),
    municipality('p-1', 'Viñales', false),
  ];
  const get = vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
    if (url === '/management/municipalities') {
      if (fails) throw new ApiError(500);
      return { data: data.map((item) => ({ ...item })) };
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
  const put = vi.spyOn(apiClient, 'put').mockImplementation(async (url: string, body: unknown) => {
    const item = data.find(({ municipalityId }) => url.includes(`/${municipalityId}/`))!;
    item.isActive = (body as { isActive: boolean }).isActive;
    return { data: item };
  });
  return { get, put };
};

const renderPage = () =>
  renderWithProviders(
    <Routes>
      <Route path="/account/municipalities" element={<ManagedMunicipalities />} />
      <Route path="/account/dashboard" element={<p>Inicio del gestor</p>} />
    </Routes>,
    { route: '/account/municipalities' },
  );

const serve = async (user: ReturnType<typeof userEvent.setup>, name: string) => {
  const add = screen.queryByRole('button', { name: 'Dar servicio en otro municipio' });
  if (add) await user.click(add);
  await user.click(await screen.findByRole('button', { name: `Dar servicio en ${name}` }));
};

describe('ManagedMunicipalities', () => {
  afterEach(() => vi.restoreAllMocks());

  it('muestra los municipios con servicio y si les falta un punto', async () => {
    mockApi();
    const { container } = renderPage();

    const [cruces, lajas, ...others] = await screen.findAllByRole('listitem');
    expect(others).toHaveLength(0);
    expect(within(cruces).getByText('Se puede contratar')).toBeInTheDocument();
    expect(within(cruces).getByText('1 punto abierto · 3 contratos')).toBeInTheDocument();
    expect(within(lajas).getByText('Falta un punto abierto')).toBeInTheDocument();
    expect(within(lajas).getByRole('link', { name: 'Añadir un punto en Lajas' })).toHaveAttribute(
      'href',
      '/account/pickup-points/new?municipality=c-2',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('da servicio en un municipio y dice qué falta', async () => {
    const user = userEvent.setup();
    const { put } = mockApi();
    renderPage();
    await screen.findAllByRole('listitem');

    await serve(user, 'Viñales');
    expect(await screen.findByText(/Viñales ya tiene servicio. Para que/)).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/municipalities/p-1/coverage', { isActive: true });
    expect(screen.getByRole('link', { name: 'Añadir un punto en Viñales' })).toHaveAttribute(
      'href',
      '/account/pickup-points/new?municipality=p-1',
    );
    expect(await screen.findByText('1 municipio')).toBeInTheDocument();

    await serve(user, 'Rodas');
    expect(
      await screen.findByText('Rodas ya tiene servicio y se puede contratar.'),
    ).toBeInTheDocument();
  });

  it('se filtran por estado y por provincia, y se da servicio desde la lista', async () => {
    const user = userEvent.setup();
    const { put } = mockApi();
    renderPage();

    const status = await screen.findByRole('combobox', { name: /estado/i });
    const names = () => screen.getAllByRole('listitem').map((item) => item.textContent);
    expect(within(status).getByRole('option', { name: 'Con servicio (2)' })).toBeInTheDocument();
    await user.selectOptions(status, 'Con servicio, falta un punto (1)');
    expect(names()).toEqual([expect.stringContaining('Lajas')]);
    await user.selectOptions(status, 'Todos (4)');
    expect(screen.getByText('4 municipios')).toBeInTheDocument();
    await user.selectOptions(status, 'Sin servicio (2)');
    await user.selectOptions(
      screen.getByRole('combobox', { name: 'Filtrar por provincia' }),
      'Pinar del Río',
    );
    expect(names()).toEqual([expect.stringMatching(/Viñales.*Sin servicio/)]);

    await user.click(screen.getByRole('button', { name: 'Dar servicio en Viñales' }));
    expect(await screen.findByText('0 municipios')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/municipalities/p-1/coverage', { isActive: true });
  });

  it('quita el servicio después de confirmarlo', async () => {
    const user = userEvent.setup();
    const { put } = mockApi();
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Quitar el servicio en Cruces' }));
    expect(screen.getByText(/En Cruces no se podrá contratar/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(put).not.toHaveBeenCalled();
    await user.click(screen.getByRole('button', { name: 'Quitar el servicio en Cruces' }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));

    expect(await screen.findByText('1 municipio con servicio')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/municipalities/c-1/coverage', {
      isActive: false,
    });
  });

  it('avisa si no se guarda', async () => {
    const user = userEvent.setup();
    const { put } = mockApi();
    put.mockRejectedValue(new ApiError(500));
    renderPage();

    await user.click(await screen.findByRole('button', { name: 'Quitar el servicio en Cruces' }));
    await user.click(screen.getByRole('button', { name: 'Confirmar' }));
    expect(await screen.findByText(/No se ha podido guardar/)).toBeInTheDocument();
    await serve(user, 'Viñales');
    expect(await screen.findByText(/No se ha podido guardar/)).toBeInTheDocument();
  });

  it('avisa si no se pueden cargar', async () => {
    mockApi({ fails: true });
    renderPage();
    expect(await screen.findByRole('alert')).toHaveTextContent('No se han podido cargar');
  });

  it('un gestor no entra: va a su inicio', async () => {
    const { get } = mockApi({ role: 'Manager' });
    renderPage();
    expect(await screen.findByText('Inicio del gestor')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith('/management/municipalities');
  });
});
