import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { DEMO_CUSTOMER, DEMO_CUSTOMER_CONTRACTS } from 'data/demo-customer';
import { DEMO_ORDER, toOrderSummary } from 'data/demo-orders';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Account } from './account';

const admin = {
  userId: 'u-1',
  email: 'admin@comgas.example',
  fullName: 'Ana Admin',
  role: 'Administrator',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: true,
  languageCode: 'es',
  isEmailConfirmed: true,
};

const manager = {
  ...admin,
  email: 'perucho@comgas.example',
  fullName: 'Perucho',
  role: 'Manager',
  twoFactorSetupRequired: false,
};

const renderAccount = () =>
  renderWithProviders(
    <Routes>
      <Route path="/account" element={<Account />} />
      <Route path="/login" element={<h1>Acceso</h1>} />
    </Routes>,
    { route: '/account' },
  );

describe('Account', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión lleva al acceso', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(new ApiError(401));
    renderAccount();

    expect(await screen.findByRole('heading', { name: 'Acceso' })).toBeInTheDocument();
  });

  it('un cliente ve sus datos, sin la línea del doble factor', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: {
        ...manager,
        fullName: 'Clara Cliente',
        email: 'clara@correo.example',
        role: 'Customer',
      },
    });
    renderAccount();

    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
    expect(screen.getByText('clara@correo.example')).toBeInTheDocument();
    expect(screen.getAllByText('Sin indicar')).toHaveLength(2);
    expect(screen.getByText('español')).toBeInTheDocument();
    expect(screen.queryByText('Doble factor')).not.toBeInTheDocument();
  });

  it('un cliente con el correo sin confirmar ve el aviso y pide otro enlace', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: {
        ...manager,
        email: 'clara@correo.example',
        role: 'Customer',
        isEmailConfirmed: false,
      },
    });
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: undefined });
    renderAccount();

    expect(await screen.findByText('Confirma tu correo')).toBeInTheDocument();
    expect(screen.getByText(/enlace a clara@correo.example/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Enviarme otro enlace' }));

    expect(await screen.findByText(/el anterior ya no vale/)).toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Enviarme otro enlace' })).not.toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/accounts/email-confirmations/resend');
  });

  it('si no se puede reenviar el enlace, lo dice', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: { ...manager, role: 'Customer', isEmailConfirmed: false },
    });
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(429));
    renderAccount();

    await user.click(await screen.findByRole('button', { name: 'Enviarme otro enlace' }));

    expect(await screen.findByText(/No hemos podido enviarlo/)).toBeInTheDocument();
  });

  it('un gestor entra sin doble factor y ve sus datos', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
    renderAccount();

    expect(await screen.findByText('Hola, Perucho.')).toBeInTheDocument();
    expect(screen.getByText('Gestor')).toBeInTheDocument();
    expect(screen.getByText('No activado')).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Activa el doble factor' }),
    ).not.toBeInTheDocument();
  });

  it('un administrador sin doble factor genera la clave y lo activa con un código', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: admin });
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValueOnce({
        data: {
          setup: { secret: 'ABCDEF234567', provisioningUri: 'otpauth://totp/COMGAS:admin' },
        },
      })
      .mockRejectedValueOnce(new ApiError(400, { code: 'InvalidTwoFactorCode' }))
      .mockResolvedValueOnce({
        data: { user: { ...admin, isTwoFactorEnabled: true, twoFactorSetupRequired: false } },
      });
    renderAccount();

    expect(await screen.findByText('Hola, Ana Admin.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Generar la clave' }));
    expect(await screen.findByText('ABCDEF234567')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Abrir en la app de autenticación' })).toHaveAttribute(
      'href',
      'otpauth://totp/COMGAS:admin',
    );

    await user.type(screen.getByLabelText(/Código de la app/), '000000');
    await user.click(screen.getByRole('button', { name: 'Activar' }));
    expect(await screen.findByText(/El código no es válido/)).toBeInTheDocument();

    await user.clear(screen.getByLabelText(/Código de la app/));
    await user.type(screen.getByLabelText(/Código de la app/), '123456');
    await user.click(screen.getByRole('button', { name: 'Activar' }));

    expect(await screen.findByText('Activado')).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Activa el doble factor' }),
    ).not.toBeInTheDocument();
    expect(post).toHaveBeenNthCalledWith(1, '/accounts/me/two-factor', { code: undefined });
    expect(post).toHaveBeenLastCalledWith('/accounts/me/two-factor', { code: '123456' });
  });

  it('si no se puede generar la clave, lo dice en lugar de quedarse callada', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: admin });
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(400, { code: 'Validation' }));
    renderAccount();

    await user.click(await screen.findByRole('button', { name: 'Generar la clave' }));

    expect(await screen.findByText(/No hemos podido generar la clave/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Generar la clave' })).toBeInTheDocument();
  });
});

describe('Mi cuenta de un cliente', () => {
  afterEach(() => vi.restoreAllMocks());

  /** Lo que falte en `responses` falla. */
  const mockCustomer = (responses: Record<string, unknown>) =>
    vi.spyOn(apiClient, 'get').mockImplementation(async (url: string) => {
      const all: Record<string, unknown> = { '/accounts/me': DEMO_CUSTOMER, ...responses };
      if (!(url in all)) throw new ApiError(500);
      return { data: all[url] };
    });
  const orders = (items: unknown[]) => ({
    pageIndex: 0,
    totalCount: items.length,
    totalPages: 1,
    items,
  });

  it('empieza por el último pedido, con qué toca hacer y repetirlo', async () => {
    mockCustomer({
      '/orders': orders([toOrderSummary(DEMO_ORDER)]),
      [`/orders/${DEMO_ORDER.reservationCode}`]: DEMO_ORDER,
      '/accounts/me/contracts': DEMO_CUSTOMER_CONTRACTS,
    });
    const { container } = renderAccount();

    expect(await screen.findByText('Pedido entregado')).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Tu último pedido' })).toBeInTheDocument();
    expect(screen.getByText('Recarga de 10 kg × 2')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ver el pedido' })).toHaveAttribute(
      'href',
      `/account/my-orders/${DEMO_ORDER.reservationCode}`,
    );
    expect(screen.getByRole('link', { name: /Repetir pedido/ })).toHaveAttribute(
      'href',
      `/buy?repeat=${DEMO_ORDER.reservationCode}`,
    );
    expect(await axe(container)).toHaveNoViolations();
  });

  it('sin contrato lleva a contratar; con contrato y sin pedidos, a comprar', async () => {
    mockCustomer({ '/orders': orders([]), '/accounts/me/contracts': [] });
    const { unmount } = renderAccount();
    expect(await screen.findByText(/necesitas un contrato/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Contratar/ })).toHaveAttribute('href', '/contract');
    unmount();
    vi.restoreAllMocks();

    mockCustomer({
      '/orders': orders([]),
      '/accounts/me/contracts': DEMO_CUSTOMER_CONTRACTS,
    });
    renderAccount();
    expect(await screen.findByRole('link', { name: 'Hacer un pedido' })).toHaveAttribute(
      'href',
      '/buy',
    );
  });

  it('si el último pedido no se puede leer, lo dice', async () => {
    mockCustomer({
      '/orders': orders([toOrderSummary(DEMO_ORDER)]),
      '/accounts/me/contracts': DEMO_CUSTOMER_CONTRACTS,
    });
    renderAccount();

    expect(await screen.findByRole('alert')).toBeInTheDocument();
    expect(screen.getByText('cliente@example.com')).toBeInTheDocument();
  });

  it('corrige sus datos; si falla, no pierde lo escrito', async () => {
    const user = userEvent.setup();
    mockCustomer({ '/orders': orders([]), '/accounts/me/contracts': [] });
    const put = vi
      .spyOn(apiClient, 'put')
      .mockRejectedValueOnce(new ApiError(500))
      .mockImplementationOnce(async (_url, body) => ({
        data: { ...DEMO_CUSTOMER, ...(body as object) },
      }));
    renderAccount();

    await user.click(await screen.findByRole('button', { name: 'Editar mis datos' }));
    expect(screen.queryByLabelText(/Correo/)).not.toBeInTheDocument();
    const name = screen.getByLabelText(/Nombre/);
    await user.clear(name);
    await user.type(name, 'Lucía R. Soto ');
    await user.clear(screen.getByLabelText(/Teléfono/));
    await user.selectOptions(screen.getByLabelText(/País/), 'CU');
    await user.selectOptions(screen.getByLabelText(/Idioma/), 'en');
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findByText(/No hemos podido guardar los cambios/)).toBeInTheDocument();
    expect(name).toHaveValue('Lucía R. Soto ');

    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findByText('Hola, Lucía R. Soto.')).toBeInTheDocument();
    expect(put).toHaveBeenLastCalledWith('/accounts/me/profile', {
      fullName: 'Lucía R. Soto',
      phone: null,
      countryId: 'CU',
      languageCode: 'en',
    });
    expect(screen.getByText('Cuba')).toBeInTheDocument();
  });

  it('cancelar deja los datos como estaban', async () => {
    const user = userEvent.setup();
    mockCustomer({ '/orders': orders([]), '/accounts/me/contracts': [] });
    renderAccount();

    await user.click(await screen.findByRole('button', { name: 'Editar mis datos' }));
    await user.type(screen.getByLabelText(/Nombre/), ' X');
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.getByText('Hola, Lucía Rodríguez.')).toBeInTheDocument();
  });
});
