import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { renderWithProviders } from 'test/test-utils';

import { Admin } from './admin';

const manager = {
  userId: 'u-1',
  email: 'gestor@comgas.example',
  fullName: 'Gestor Uno',
  role: 'Manager',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: true,
  languageCode: 'es',
};

const renderAdmin = () =>
  renderWithProviders(
    <Routes>
      <Route path="/admin" element={<Admin />} />
      <Route path="/login" element={<h1>Acceso</h1>} />
    </Routes>,
    { route: '/admin' },
  );

describe('Admin', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión lleva al acceso', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(new ApiError(401));
    renderAdmin();

    expect(await screen.findByRole('heading', { name: 'Acceso' })).toBeInTheDocument();
  });

  it('un cliente no entra al panel', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { ...manager, role: 'Customer' } });
    renderAdmin();

    expect(await screen.findByRole('heading', { name: 'Acceso' })).toBeInTheDocument();
  });

  it('un gestor sin doble factor genera la clave y lo activa con un código', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValueOnce({
        data: {
          setup: { secret: 'ABCDEF234567', provisioningUri: 'otpauth://totp/COMGAS:gestor' },
        },
      })
      .mockRejectedValueOnce(new ApiError(400, { code: 'InvalidTwoFactorCode' }))
      .mockResolvedValueOnce({
        data: { user: { ...manager, isTwoFactorEnabled: true, twoFactorSetupRequired: false } },
      });
    renderAdmin();

    expect(await screen.findByText('Hola, Gestor Uno.')).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Generar la clave' }));
    expect(await screen.findByText('ABCDEF234567')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Abrir en la app de autenticación' })).toHaveAttribute(
      'href',
      'otpauth://totp/COMGAS:gestor',
    );

    await user.type(screen.getByLabelText(/Código de la app/), '000000');
    await user.click(screen.getByRole('button', { name: 'Activar' }));
    expect(await screen.findByText(/El código no es válido/)).toBeInTheDocument();

    await user.clear(screen.getByLabelText(/Código de la app/));
    await user.type(screen.getByLabelText(/Código de la app/), '123456');
    await user.click(screen.getByRole('button', { name: 'Activar' }));

    expect(await screen.findByRole('heading', { name: 'Panel de gestión' })).toBeInTheDocument();
    expect(
      screen.queryByRole('heading', { name: 'Activa el doble factor' }),
    ).not.toBeInTheDocument();
    expect(post).toHaveBeenNthCalledWith(1, '/accounts/me/two-factor', { code: undefined });
    expect(post).toHaveBeenLastCalledWith('/accounts/me/two-factor', { code: '123456' });
  });

  it('si no se puede generar la clave, lo dice en lugar de quedarse callada', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(400, { code: 'Validation' }));
    renderAdmin();

    await user.click(await screen.findByRole('button', { name: 'Generar la clave' }));

    expect(await screen.findByText(/No hemos podido generar la clave/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Generar la clave' })).toBeInTheDocument();
  });

  it('cerrar sesión lleva al acceso', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({
      data: { ...manager, isTwoFactorEnabled: true, twoFactorSetupRequired: false },
    });
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue({ data: undefined });
    renderAdmin();

    await user.click(await screen.findByRole('button', { name: 'Cerrar sesión' }));

    expect(await screen.findByRole('heading', { name: 'Acceso' })).toBeInTheDocument();
    expect(remove).toHaveBeenCalledWith('/sessions/current');
  });
});
