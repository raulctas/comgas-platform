import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { Managers } from 'pages/managers';
import { axe } from 'src/test/axe';
import { renderWithProviders } from 'src/test/test-utils';

import { Customers } from '.';

const account = (role: string) => ({
  userId: 'u-1',
  email: 'perucho@comgas.example',
  fullName: 'Perucho Pérez',
  role,
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
  isEmailConfirmed: true,
});

const contract = (contractNumber: string, ordersQuantity: number, openOrdersQuantity: number) => ({
  contractNumber,
  status: 'Active',
  municipalityName: 'Cruces',
  ordersQuantity,
  openOrdersQuantity,
});

const customers = [
  {
    customerId: 'c-1',
    status: 'Active',
    countryId: 'ES',
    languageCode: 'es',
    fullName: 'Ana López',
    email: 'ana@example.com',
    phone: '+53 5 123 4567',
    contracts: [contract('CG-2026-000001-1', 3, 1), contract('CG-2026-000002-9', 2, 0)],
  },
  {
    customerId: 'c-2',
    status: 'Unconfirmed',
    countryId: 'CU',
    languageCode: 'en',
    fullName: 'Berta Gil',
    email: 'berta@example.com',
    phone: null,
    contracts: [],
  },
  {
    customerId: 'c-3',
    status: 'WithoutAccount',
    countryId: null,
    languageCode: null,
    fullName: 'Carlos Ruiz',
    email: 'carlos@example.com',
    phone: '+5355000003',
    contracts: [{ ...contract('CG-2026-000003-7', 0, 0), status: 'Suspended' }],
  },
];

const staff = [
  {
    userId: 'm-1',
    email: 'perucho@comgas.example',
    fullName: 'Perucho Pérez',
    role: 'Manager',
    pickupPoints: [{ pickupPointId: 'pp-1', name: 'COMGAS Cruces' }],
    isActive: true,
    isInvitationPending: false,
    isTwoFactorEnabled: false,
    lastLoginAt: '2026-12-22T14:00:00Z',
  },
  {
    userId: 'm-2',
    email: 'nuevo@comgas.example',
    fullName: 'Nuevo Gestor',
    role: 'Manager',
    pickupPoints: [],
    isActive: true,
    isInvitationPending: true,
    isTwoFactorEnabled: false,
    lastLoginAt: null,
  },
  {
    userId: 'm-3',
    email: 'antiguo@comgas.example',
    fullName: 'Antiguo Gestor',
    role: 'Manager',
    pickupPoints: [],
    isActive: false,
    isInvitationPending: false,
    isTwoFactorEnabled: false,
    lastLoginAt: null,
  },
  {
    userId: 'a-1',
    email: 'admin@comgas.example',
    fullName: 'Una Administradora',
    role: 'Administrator',
    pickupPoints: [],
    isActive: true,
    isInvitationPending: false,
    isTwoFactorEnabled: true,
    lastLoginAt: null,
  },
];

const points = ['Cruces', 'Trinidad'].map((name, index) => ({
  pickupPointId: `pp-${index + 1}`,
  name: `COMGAS ${name}`,
  openingHours: [],
  availableProductIds: [],
  soldOutProductIds: [],
  lastItems: [],
  backOnSaleDates: [],
}));

const mockApi = (role: string, respond: (url: string, config?: unknown) => unknown) =>
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: unknown) => {
    if (url === '/accounts/me') return { data: account(role) };
    if (url === '/management/orders/pickup-points') {
      return { data: role === 'Manager' ? points.slice(0, 1) : points };
    }
    return { data: url === '/management/pickup-points' ? points : respond(url, config) };
  });

const page = (items: unknown[], totalPages = 1) => ({
  pageIndex: 0,
  totalCount: items.length,
  totalPages,
  items,
});

const renderAt = (route: string) =>
  renderWithProviders(
    <Routes>
      <Route path="/account/customers" element={<Customers />} />
      <Route path="/account/managers" element={<Managers />} />
      <Route path="/account/dashboard" element={<p>Inicio del gestor</p>} />
    </Routes>,
    { route },
  );

afterEach(() => vi.restoreAllMocks());

describe('Customers', () => {
  it('muestra los datos, los contratos y los pedidos de cada cliente', async () => {
    mockApi('Manager', () => page(customers));
    const { container } = renderAt('/account/customers');

    expect(await screen.findByRole('heading', { name: 'Mis clientes' })).toBeInTheDocument();
    expect(await screen.findByText('3 clientes')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+53 5 123 4567' })).toHaveAttribute(
      'href',
      'tel:+5351234567',
    );
    expect(screen.getByRole('link', { name: '3 pedidos (1 abierto)' })).toHaveAttribute(
      'href',
      '/account/orders?search=CG-2026-000001-1',
    );
    // Sin pedidos abiertos, el enlace lleva al historial.
    expect(screen.getByRole('link', { name: '2 pedidos' })).toHaveAttribute(
      'href',
      '/account/orders?tab=history&search=CG-2026-000002-9',
    );

    const row = (name: string) => within(screen.getByText(name).closest('li') as HTMLElement);
    expect(row('Berta Gil').getByText('Sin contrato')).toBeInTheDocument();
    expect(row('Berta Gil').getByText('Correo sin confirmar')).toBeInTheDocument();
    expect(row('Carlos Ruiz').getByText('Sin cuenta en la web')).toBeInTheDocument();
    expect(row('Carlos Ruiz').queryByText('Correo sin confirmar')).not.toBeInTheDocument();
    expect(row('Carlos Ruiz').getByText(/Contrato no activo · Sin pedidos/)).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('el administrador los ve todos, busca y pasa de página', async () => {
    const user = userEvent.setup();
    const get = mockApi('Administrator', (_, config) =>
      (config as { params: { search?: string } }).params.search === 'nadie'
        ? page([])
        : page(customers, 2),
    );
    const lastParams = () => (get.mock.lastCall?.[1] as { params: object }).params;
    renderAt('/account/customers');

    expect(await screen.findByRole('heading', { name: 'Clientes' })).toBeInTheDocument();
    await user.click(await screen.findByRole('button', { name: 'Siguiente' }));
    expect(await screen.findByText('Página 2 de 2')).toBeInTheDocument();
    expect(lastParams()).toMatchObject({ pageIndex: 1 });

    await user.type(screen.getByRole('searchbox', { name: /Buscar por nombre/ }), ' nadie {Enter}');
    expect(await screen.findByText('No hay clientes con esos filtros.')).toBeInTheDocument();
    expect(lastParams()).toMatchObject({ search: 'nadie', pageIndex: 0 });
    await user.click(screen.getByRole('button', { name: 'Quitar los filtros' }));
    expect(await screen.findByText('Ana López')).toBeInTheDocument();
  });

  it('el gestor busca y filtra, pero no puede añadir, editar ni eliminar', async () => {
    const user = userEvent.setup();
    const get = mockApi('Manager', () => page(customers));
    renderAt('/account/customers');

    expect(await screen.findByText('Ana López')).toBeInTheDocument();
    for (const name of [/Añadir/, /Editar/, /Eliminar/, /acceso/, /Confirmar/]) {
      expect(screen.queryByRole('button', { name })).not.toBeInTheDocument();
    }
    await user.selectOptions(screen.getByRole('combobox', { name: /estado/i }), 'Unconfirmed');
    await vi.waitFor(() =>
      expect((get.mock.lastCall?.[1] as { params: object }).params).toMatchObject({
        status: 'Unconfirmed',
        pageIndex: 0,
      }),
    );
  });

  it('la dirección los filtra por punto y solo los consulta', async () => {
    const user = userEvent.setup();
    const get = mockApi('AdministrativeDirector', () => page(customers));
    const { container } = renderAt('/account/customers');

    expect(await screen.findByRole('heading', { name: 'Clientes' })).toBeInTheDocument();
    expect(await screen.findByText('Ana López')).toBeInTheDocument();
    expect(
      screen.queryByRole('button', { name: /Añadir|Editar|Eliminar/ }),
    ).not.toBeInTheDocument();

    await user.selectOptions(
      screen.getByRole('combobox', { name: /Punto/ }),
      await screen.findByRole('option', { name: 'COMGAS Trinidad' }),
    );
    expect(get).toHaveBeenCalledWith('/management/customers', {
      params: expect.objectContaining({ pickupPointId: 'pp-2', pageIndex: 0 }),
    });
    // Los pedidos que se cuentan son los de ese punto, y el enlace también.
    expect(await screen.findByRole('link', { name: '3 pedidos (1 abierto)' })).toHaveAttribute(
      'href',
      '/account/orders?search=CG-2026-000001-1&point=pp-2',
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('un gestor con un solo punto no tiene ese filtro', async () => {
    mockApi('Manager', () => page(customers));
    renderAt('/account/customers');

    expect(await screen.findByText('Ana López')).toBeInTheDocument();
    expect(screen.queryByRole('combobox', { name: /Punto/ })).not.toBeInTheDocument();
  });

  it('el administrador añade un cliente, y le explica si el correo ya existe', async () => {
    const user = userEvent.setup();
    mockApi('Administrator', () => page(customers));
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(409, { code: 'Duplicated' }));
    const { container } = renderAt('/account/customers');

    await user.click(await screen.findByRole('button', { name: 'Añadir un cliente' }));
    await user.type(screen.getByRole('textbox', { name: /Nombre/ }), ' Rosa Gil ');
    await user.type(screen.getByRole('textbox', { name: /Correo/ }), 'rosa@example.com');
    await user.selectOptions(screen.getByRole('combobox', { name: /País/ }), 'ES');
    expect(await axe(container)).toHaveNoViolations();
    const invite = screen.getByRole('button', { name: 'Añadir y enviar la invitación' });
    await user.click(invite);
    expect(await screen.findByText('Ya hay una cuenta con ese correo.')).toBeInTheDocument();
    post.mockResolvedValue({ data: {} });
    await user.click(invite);

    expect(await screen.findByText(/^Rosa Gil: cuenta creada/)).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith('/management/customers', {
      fullName: 'Rosa Gil',
      email: 'rosa@example.com',
      phone: null,
      countryId: 'ES',
      languageCode: 'es',
    });
  });

  it('el administrador corrige sus datos', async () => {
    const user = userEvent.setup();
    mockApi('Administrator', () => page(customers));
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });
    renderAt('/account/customers');

    await user.click(await screen.findByRole('button', { name: 'Editar: Ana López' }));
    expect(screen.getByText(/se corrigen en la ficha del contrato/)).toBeInTheDocument();
    const email = screen.getByRole('textbox', { name: /Correo/ });
    await user.clear(email);
    await user.type(email, 'nueva@example.com');
    await user.click(screen.getByRole('button', { name: 'Guardar' }));

    expect(await screen.findByText('Ana López: datos guardados.')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith(
      '/management/customers/c-1',
      expect.objectContaining({ email: 'nueva@example.com', countryId: 'ES', languageCode: 'es' }),
    );
  });

  it('el administrador confirma el correo, quita y devuelve el acceso y elimina', async () => {
    const user = userEvent.setup();
    const blocked = {
      ...customers[1],
      customerId: 'c-4',
      fullName: 'Darío Paz',
      status: 'Blocked',
    };
    const invited = { ...customers[1], customerId: 'c-5', fullName: 'Eva Sol', status: 'Invited' };
    mockApi('Administrator', () => page([...customers, blocked, invited]));
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: undefined });
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });
    const remove = vi
      .spyOn(apiClient, 'delete')
      .mockRejectedValueOnce(new ApiError(409, { code: 'CustomerHasPendingOrders' }))
      .mockResolvedValue({ data: undefined });
    renderAt('/account/customers');
    const run = async (action: string, name: string, done: RegExp) => {
      await user.click(await screen.findByRole('button', { name: `${action}: ${name}` }));
      await user.click(screen.getByRole('button', { name: action }));
      expect(await screen.findByText(done)).toBeInTheDocument();
    };

    await run('Confirmar el correo', 'Berta Gil', /^Berta Gil: correo confirmado/);
    expect(post).toHaveBeenLastCalledWith('/management/customers/c-2/email-confirmation');
    await run('Reenviar la invitación', 'Eva Sol', /^Eva Sol: invitación enviada/);
    expect(post).toHaveBeenLastCalledWith('/management/customers/c-5/invitations');
    await run('Quitar el acceso', 'Ana López', /^Ana López: ya no tiene acceso/);
    expect(put).toHaveBeenLastCalledWith('/management/customers/c-1/access', { isActive: false });
    await run('Devolver el acceso', 'Darío Paz', /^Darío Paz: vuelve a tener/);
    expect(put).toHaveBeenLastCalledWith('/management/customers/c-4/access', { isActive: true });
    await run('Eliminar', 'Ana López', /Tiene pedidos abiertos o dinero por devolver/);
    await user.click(screen.getByRole('button', { name: 'Eliminar' }));
    expect(await screen.findByText('Ana López: cuenta eliminada.')).toBeInTheDocument();
    expect(remove).toHaveBeenLastCalledWith('/management/customers/c-1');
    expect(screen.queryByRole('button', { name: /Carlos Ruiz/ })).not.toBeInTheDocument();
  });

  it('avisa si no se pueden cargar o si aún no hay ninguno', async () => {
    mockApi('Manager', () => {
      throw new ApiError(500);
    });
    const { unmount } = renderAt('/account/customers');
    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos podido cargar');
    unmount();
    vi.restoreAllMocks();

    mockApi('Manager', () => page([]));
    renderAt('/account/customers');
    expect(await screen.findByText('Todavía no hay clientes.')).toBeInTheDocument();
  });
});

describe('Managers', () => {
  it('el administrador ve el equipo, su estado, su punto y su último acceso', async () => {
    mockApi('Administrator', () => staff);
    const { container } = renderAt('/account/managers');

    expect(await screen.findByText('Perucho Pérez')).toBeInTheDocument();
    expect(screen.getAllByRole('listitem')).toHaveLength(4);
    expect(screen.getByText('Una Administradora')).toBeInTheDocument();
    expect(screen.getAllByText('Activo', { selector: 'span' })).toHaveLength(2);
    expect(screen.getByText('Invitación pendiente', { selector: 'span' })).toBeInTheDocument();
    expect(screen.getByText('De baja', { selector: 'span' })).toBeInTheDocument();
    expect(screen.getByText('Gestor · COMGAS Cruces')).toBeInTheDocument();
    expect(screen.getByText(/^Último acceso: 22 dic 2026/)).toBeInTheDocument();
    expect(screen.getByRole('status')).toHaveTextContent('4 personas');
    expect(screen.getAllByText('Sin punto de entrega: no ve ningún pedido.')).toHaveLength(2);
    expect(screen.getAllByText(/Todavía no ha entrado/)).toHaveLength(3);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('se buscan sin acentos y se filtran por estado', async () => {
    const user = userEvent.setup();
    mockApi('Administrator', () => staff);
    renderAt('/account/managers');

    await user.type(await screen.findByRole('searchbox'), 'perez{Enter}');
    expect(await screen.findAllByRole('listitem')).toHaveLength(1);
    await user.selectOptions(screen.getByRole('combobox', { name: /estado/i }), 'Inactive');
    expect(await screen.findByText('No hay nadie con esos filtros.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Quitar los filtros' }));
    expect(await screen.findAllByRole('listitem')).toHaveLength(4);
  });

  it('se añaden, se editan y se eliminan', async () => {
    const user = userEvent.setup();
    mockApi('Administrator', () => staff);
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: {} });
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue({ data: undefined });
    renderAt('/account/managers');

    await user.click(await screen.findByRole('button', { name: 'Añadir a una persona' }));
    await user.type(screen.getByRole('textbox', { name: /Nombre/ }), 'Gestor Dos');
    await user.type(screen.getByRole('textbox', { name: /Correo/ }), 'dos@comgas.example');
    await user.click(screen.getByRole('button', { name: 'Añadir y enviar la invitación' }));
    expect(screen.getByText('Marca al menos un punto de entrega.')).toBeInTheDocument();
    expect(post).not.toHaveBeenCalled();
    await user.click(await screen.findByRole('checkbox', { name: 'COMGAS Cruces' }));
    await user.click(screen.getByRole('checkbox', { name: 'COMGAS Trinidad' }));
    await user.click(screen.getByRole('checkbox', { name: 'COMGAS Cruces' }));
    await user.click(screen.getByRole('checkbox', { name: 'COMGAS Cruces' }));
    await user.click(screen.getByRole('button', { name: 'Añadir y enviar la invitación' }));
    expect(await screen.findByText(/^Gestor Dos: cuenta creada/)).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/management/staff-members', {
      fullName: 'Gestor Dos',
      email: 'dos@comgas.example',
      role: 'Manager',
      pickupPointIds: ['pp-2', 'pp-1'],
      languageCode: 'es',
    });

    await user.click(screen.getByRole('button', { name: 'Editar: Nuevo Gestor' }));
    await user.selectOptions(
      screen.getByRole('combobox', { name: /Rol/ }),
      'AdministrativeDirector',
    );
    expect(screen.queryByRole('group', { name: 'Puntos de entrega' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findByText('Nuevo Gestor: datos guardados.')).toBeInTheDocument();
    expect(put).toHaveBeenCalledWith('/management/staff-members/m-2', {
      fullName: 'Nuevo Gestor',
      email: 'nuevo@comgas.example',
      role: 'AdministrativeDirector',
      pickupPointIds: [],
    });

    await user.click(
      screen.getByRole('button', { name: 'Quitar el doble factor: Una Administradora' }),
    );
    await user.click(screen.getByRole('button', { name: 'Quitar el doble factor' }));
    expect(await screen.findByText(/doble factor quitado/)).toBeInTheDocument();
    expect(remove).toHaveBeenLastCalledWith('/management/staff-members/a-1/two-factor');

    await user.click(screen.getByRole('button', { name: 'Eliminar: Antiguo Gestor' }));
    expect(screen.getByText(/sigue en el historial con su nombre/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Eliminar' }));
    expect(await screen.findByText('Antiguo Gestor: cuenta eliminada.')).toBeInTheDocument();
    expect(remove).toHaveBeenLastCalledWith('/management/staff-members/m-3');
  });

  it('con la propia cuenta solo se corrigen los datos', async () => {
    const user = userEvent.setup();
    mockApi('Administrator', () => [{ ...staff[3], userId: 'u-1' }]);
    renderAt('/account/managers');

    await user.click(await screen.findByRole('button', { name: 'Editar: Una Administradora' }));
    expect(screen.queryByRole('combobox', { name: /Rol/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.queryByRole('button', { name: /Eliminar|acceso/ })).not.toBeInTheDocument();
  });

  it('avisa si no se pueden cargar o si no hay ninguno', async () => {
    mockApi('Administrator', () => {
      throw new ApiError(500);
    });
    const { unmount } = renderAt('/account/managers');
    expect(await screen.findByRole('alert')).toHaveTextContent('No hemos podido cargar el equipo');
    unmount();
    vi.restoreAllMocks();

    mockApi('Administrator', () => []);
    renderAt('/account/managers');
    expect(await screen.findByText('Todavía no hay nadie en el equipo.')).toBeInTheDocument();
  });

  it('un gestor no los ve: va a su inicio', async () => {
    const get = mockApi('Manager', () => staff);
    renderAt('/account/managers');

    expect(await screen.findByText('Inicio del gestor')).toBeInTheDocument();
    expect(get).not.toHaveBeenCalledWith('/management/staff-members');
  });
});
