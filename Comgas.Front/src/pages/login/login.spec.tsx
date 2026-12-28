import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { renderWithProviders } from 'test/test-utils';

import { Login } from './login';

const manager = {
  userId: 'u-1',
  email: 'gestor@comgas.example',
  fullName: 'Gestor Uno',
  role: 'Manager',
  isTwoFactorEnabled: true,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

const renderLogin = () =>
  renderWithProviders(
    <Routes>
      <Route path="/login" element={<Login />} />
      <Route path="/account/dashboard" element={<h1>Inicio</h1>} />
      <Route path="/account" element={<h1>Mi cuenta</h1>} />
      <Route path="/" element={<h1>Inicio</h1>} />
    </Routes>,
    { route: '/login' },
  );

const fillIn = async (user: ReturnType<typeof userEvent.setup>) => {
  await user.type(screen.getByLabelText(/Correo electrónico/), ' gestor@comgas.example ');
  await user.type(screen.getByLabelText(/^Contraseña/), 'una contraseña larga');
};

describe('Login', () => {
  afterEach(() => vi.restoreAllMocks());

  it('un gestor entra y va a su inicio', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: manager });
    renderLogin();

    await fillIn(user);
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));

    expect(await screen.findByRole('heading', { name: 'Inicio' })).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/sessions', {
      email: 'gestor@comgas.example',
      password: 'una contraseña larga',
      twoFactorCode: undefined,
    });
  });

  it('un administrador va a su inicio y un cliente sigue en la web', async () => {
    const user = userEvent.setup();
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValue({ data: { ...manager, role: 'Administrator' } });
    const { unmount } = renderLogin();
    await fillIn(user);
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));
    expect(await screen.findByRole('heading', { name: 'Inicio' })).toBeInTheDocument();
    unmount();

    post.mockResolvedValue({ data: { ...manager, role: 'Customer' } });
    renderLogin();
    await fillIn(user);
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));
    expect(await screen.findByRole('heading', { name: 'Inicio' })).toBeInTheDocument();
  });

  it('un administrador sin doble factor va a Mi cuenta a activarlo', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'post').mockResolvedValue({
      data: { ...manager, role: 'Administrator', twoFactorSetupRequired: true },
    });
    renderLogin();

    await fillIn(user);
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));

    expect(await screen.findByRole('heading', { name: 'Mi cuenta' })).toBeInTheDocument();
  });

  it('si hace falta el código del doble factor, lo pide sin mostrar un error', async () => {
    const user = userEvent.setup();
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(400, { code: 'TwoFactorCodeRequired' }))
      .mockResolvedValueOnce({ data: manager });
    renderLogin();

    await fillIn(user);
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));
    const code = await screen.findByLabelText(/Código de la app/);

    expect(screen.queryByRole('alert')).not.toBeInTheDocument();

    await user.type(code, '123456');
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));

    expect(await screen.findByRole('heading', { name: 'Inicio' })).toBeInTheDocument();
    expect(post).toHaveBeenLastCalledWith(
      '/sessions',
      expect.objectContaining({ twoFactorCode: '123456' }),
    );
  });

  it.each([
    ['InvalidCredentials', 'El correo o la contraseña no son correctos.'],
    ['AccountLocked', /dentro de 15 minutos/],
    ['InvalidTwoFactorCode', /El código no es válido/],
    [undefined, 'Algo ha fallado. Inténtalo de nuevo.'],
  ] as const)('explica el error %s', async (code, message) => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(code ? 400 : 500, { code }));
    renderLogin();

    await fillIn(user);
    await user.click(screen.getByRole('button', { name: 'Iniciar sesión' }));

    expect(await screen.findByText(message)).toBeInTheDocument();
  });

  it('enlaza a restablecer la contraseña', () => {
    renderLogin();

    expect(screen.getByRole('link', { name: '¿Has olvidado la contraseña?' })).toHaveAttribute(
      'href',
      '/reset-password',
    );
  });
});
