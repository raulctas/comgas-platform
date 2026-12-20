import { screen } from '@testing-library/react';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { renderWithProviders } from 'test/test-utils';

import { ConfirmEmail } from './confirm-email';

describe('ConfirmEmail', () => {
  afterEach(() => vi.restoreAllMocks());

  it('confirma el correo una sola vez al abrir el enlace', async () => {
    const post = vi.spyOn(apiClient, 'post').mockResolvedValue({ data: undefined });
    renderWithProviders(<ConfirmEmail />, { route: '/confirm-email?userId=u-1&token=abc' });

    expect(await screen.findByText('Gracias, tu correo ya está confirmado.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ir a Mi cuenta' })).toHaveAttribute(
      'href',
      '/account',
    );
    expect(post).toHaveBeenCalledTimes(1);
    expect(post).toHaveBeenCalledWith('/accounts/email-confirmations', {
      userId: 'u-1',
      token: 'abc',
    });
  });

  it('con un enlace caducado o usado, lo explica', async () => {
    vi.spyOn(apiClient, 'post').mockRejectedValue(new ApiError(400, { code: 'InvalidToken' }));
    renderWithProviders(<ConfirmEmail />, { route: '/confirm-email?userId=u-1&token=old' });

    expect(await screen.findByText(/ya se ha usado o ha caducado/)).toBeInTheDocument();
  });

  it('sin los datos del enlace, ni lo intenta', () => {
    const post = vi.spyOn(apiClient, 'post');
    renderWithProviders(<ConfirmEmail />, { route: '/confirm-email?userId=u-1' });

    expect(screen.getByText(/ya se ha usado o ha caducado/)).toBeInTheDocument();
    expect(post).not.toHaveBeenCalled();
  });
});
