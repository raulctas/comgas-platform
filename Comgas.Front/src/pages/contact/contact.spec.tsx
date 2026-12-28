import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { apiClient } from 'libs/api/api-client';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Contact } from './contact';

describe('Contact', () => {
  afterEach(() => vi.restoreAllMocks());

  it('envía la consulta sin preguntar el tipo ni el punto, y da el número', async () => {
    const user = userEvent.setup();
    const post = vi
      .spyOn(apiClient, 'post')
      .mockResolvedValue({ data: { trackingCode: 'K7M2P9QX' } });
    const { container } = renderWithProviders(<Contact />);
    const form = within(screen.getByRole('region', { name: 'Escríbenos' }));

    expect(form.queryByRole('combobox')).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
    await user.type(form.getByLabelText(/Tu mensaje/), '¿Abrís en enero?');
    await user.type(form.getByLabelText(/Tu nombre/), 'Ana');
    await user.type(form.getByLabelText(/Tu correo/), 'ana@example.com');
    await user.click(form.getByRole('button', { name: 'Enviar' }));

    expect(post).toHaveBeenCalledWith('/complaints', {
      type: 'Contact',
      pickupPointId: null,
      reservationCode: null,
      message: '¿Abrís en enero?',
      senderName: 'Ana',
      senderEmail: 'ana@example.com',
      languageCode: 'es',
    });
    expect(await screen.findByRole('status')).toHaveTextContent(/K7M2P9QX.*ana@example.com/);
    await user.click(screen.getByRole('button', { name: 'Enviar otro mensaje' }));
    expect(screen.getByLabelText(/Tu mensaje/)).toHaveValue('');
  });

  it('deja el correo a la vista y enlaza a preguntas, privacidad y quejas', () => {
    renderWithProviders(<Contact />);

    const links: [string, string][] = [
      ['info@energycomgas.com', 'mailto:info@energycomgas.com'],
      ['Preguntas frecuentes', '/faq'],
      ['política de privacidad', '/privacy'],
      ['Quejas y sugerencias', '/complaints'],
    ];
    links.forEach(([name, href]) =>
      expect(screen.getByRole('link', { name })).toHaveAttribute('href', href),
    );
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<Contact />, { language: 'en' });

    expect(screen.getByRole('heading', { level: 1, name: 'Contact' })).toBeInTheDocument();
    expect(screen.getByRole('region', { name: 'Write to us' })).toBeInTheDocument();
    expect(screen.getByLabelText(/Your message/)).toBeInTheDocument();
  });
});
