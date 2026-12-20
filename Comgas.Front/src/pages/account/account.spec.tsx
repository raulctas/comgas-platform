import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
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
    expect(screen.getByText('Cliente')).toBeInTheDocument();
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
