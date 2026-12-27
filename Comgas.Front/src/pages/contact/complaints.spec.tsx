import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Complaints } from './complaints';

const mockAccount = (account: object | null) => {
  const original = apiClient.get.bind(apiClient);
  vi.spyOn(apiClient, 'get').mockImplementation(async (url: string, config?: object) => {
    if (url !== '/accounts/me') return original(url, config);
    if (!account) throw new ApiError(401);
    return { data: account };
  });
};

const point = async () =>
  (await screen.findAllByRole('option', { name: /^COMGAS/ }))[0] as HTMLOptionElement;

describe('Complaints', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin cuenta, envía la queja con su punto y su pedido y da el número', async () => {
    const user = userEvent.setup();
    mockAccount(null);
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValue({ data: { trackingCode: 'K7M2P9QX' } });
    const { container } = renderWithProviders(<Complaints />);
    const chosen = await point();

    expect(await axe(container)).toHaveNoViolations();
    await user.selectOptions(screen.getByLabelText(/Qué quieres enviarnos/), 'Queja');
    await user.selectOptions(screen.getByLabelText(/Sobre qué punto/), chosen);
    await user.type(screen.getByLabelText(/Código del pedido/), ' x5j8jfwyf8 ');
    await user.type(screen.getByLabelText(/Cuéntanos/), 'Venía sin tapón.');
    await user.type(screen.getByLabelText(/Tu nombre/), 'Ana');
    await user.type(screen.getByLabelText(/Tu correo/), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar' }));

    expect(post).toHaveBeenCalledWith('/complaints', {
      type: 'Complaint',
      pickupPointId: chosen.value,
      reservationCode: 'X5J8JFWYF8',
      message: 'Venía sin tapón.',
      senderName: 'Ana',
      senderEmail: 'ana@example.com',
      languageCode: 'es',
    });
    expect(await screen.findByRole('status')).toHaveTextContent(/K7M2P9QX.*ana@example.com/);
    expect(await axe(container)).toHaveNoViolations();

    await user.click(screen.getByRole('button', { name: 'Enviar otra' }));
    expect(screen.getByLabelText(/Cuéntanos/)).toHaveValue('');
  });

  it('con cuenta ya salen el nombre y el correo, y si falla no se pierde lo escrito', async () => {
    const user = userEvent.setup();
    mockAccount({ userId: 'u-1', fullName: 'Lucía', email: 'lucia@example.com', role: 'Customer' });
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(429))
      .mockRejectedValueOnce(new ApiError(500));
    renderWithProviders(<Complaints />, { language: 'en' });

    expect(await screen.findByDisplayValue('Lucía')).toBeInTheDocument();
    await user.selectOptions(screen.getByLabelText(/would you like to send/), 'Suggestion');
    await user.selectOptions(
      screen.getByLabelText(/Which pickup point/),
      'It is not about a pickup point',
    );
    await user.type(screen.getByLabelText(/Tell us about it/), 'Open on Sundays.');
    await user.click(screen.getByRole('button', { name: 'Send' }));
    expect(await screen.findByRole('alert')).toHaveTextContent(/Too many messages/);

    await user.click(screen.getByRole('button', { name: 'Send' }));
    expect(await screen.findByText(/Try again in a few minutes/)).toBeInTheDocument();
    expect(screen.getByLabelText(/Tell us about it/)).toHaveValue('Open on Sundays.');
    expect(post).toHaveBeenLastCalledWith(
      '/complaints',
      expect.objectContaining({
        pickupPointId: null,
        reservationCode: null,
        senderEmail: 'lucia@example.com',
        languageCode: 'en',
      }),
    );
  });
});
