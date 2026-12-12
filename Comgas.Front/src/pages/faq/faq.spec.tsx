import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Faq } from './faq';

describe('Faq', () => {
  it('agrupa las preguntas y las abre al pulsarlas', async () => {
    const user = userEvent.setup();
    renderWithProviders(<Faq />);

    expect(screen.getByRole('heading', { level: 2, name: 'Recogida' })).toBeInTheDocument();
    const question = screen.getByText('¿Qué tengo que llevar al punto?');
    const details = question.closest('details')!;
    expect(details).not.toHaveAttribute('open');

    await user.click(question);

    expect(details).toHaveAttribute('open');
    expect(screen.getByText(/El código QR que llega por correo/)).toBeVisible();
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<Faq />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Frequently asked questions' }),
    ).toBeInTheDocument();
    expect(screen.getByText('Can a relative outside Cuba buy for me?')).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Faq />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
