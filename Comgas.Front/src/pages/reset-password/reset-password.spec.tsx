import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { renderWithProviders } from 'test/test-utils';

import { ResetPassword } from './reset-password';

describe('ResetPassword', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin enlace, pide el correo y avisa sin decir si la cuenta existe', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: undefined });
    renderWithProviders(<ResetPassword />, { route: '/reset-password' });

    expect(screen.getByRole('heading', { name: 'Restablecer la contraseña' })).toBeInTheDocument();
    await user.type(screen.getByLabelText(/Correo electrónico/), ' ana@comgas.example ');
    await user.click(screen.getByRole('button', { name: 'Enviarme el enlace' }));

    expect(
      await screen.findByText(/te hemos enviado un enlace que vale 1 hora/),
    ).toBeInTheDocument();
    expect(post).toHaveBeenCalledWith('/password-resets', { email: 'ana@comgas.example' });
  });

  it('con el enlace de la invitación, crea la contraseña y lleva a entrar', async () => {
    const user = userEvent.setup();
    const put = vi.spyOn(apiClient, 'put').mockResolvedValue({ data: undefined });
    renderWithProviders(<ResetPassword />, {
      route: '/reset-password?email=gestor%40comgas.example&token=abc&invite=1',
    });

    expect(screen.getByRole('heading', { name: 'Crea tu contraseña' })).toBeInTheDocument();
    expect(screen.getByLabelText(/Correo electrónico/)).toHaveValue('gestor@comgas.example');
    await user.type(screen.getByLabelText(/Contraseña nueva/), 'una contraseña larga');
    await user.click(screen.getByRole('button', { name: 'Guardar la contraseña' }));

    expect(await screen.findByText(/Ya puedes entrar con tu correo/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveAttribute('href', '/login');
    expect(put).toHaveBeenCalledWith('/password-resets', {
      email: 'gestor@comgas.example',
      token: 'abc',
      password: 'una contraseña larga',
    });
  });

  it('con un enlace caducado, lo explica', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'put').mockRejectedValue(new ApiError(400, { code: 'InvalidToken' }));
    renderWithProviders(<ResetPassword />, {
      route: '/reset-password?email=ana%40comgas.example&token=old',
    });

    expect(screen.getByRole('heading', { name: 'Restablecer la contraseña' })).toBeInTheDocument();
    await user.type(screen.getByLabelText(/Contraseña nueva/), 'una contraseña larga');
    await user.click(screen.getByRole('button', { name: 'Guardar la contraseña' }));

    expect(await screen.findByText(/Ha caducado o ya se usó/)).toBeInTheDocument();
  });
});
