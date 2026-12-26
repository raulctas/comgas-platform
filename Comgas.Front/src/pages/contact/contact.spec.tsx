import { screen, within } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Contact } from './contact';

describe('Contact', () => {
  it('abre un correo con el asunto puesto y deja la dirección a la vista', () => {
    renderWithProviders(<Contact />);
    const panel = within(screen.getByRole('region', { name: 'Escríbenos' }));

    expect(panel.getByRole('link', { name: 'Escribir un correo' })).toHaveAttribute(
      'href',
      'mailto:info@energycomgas.com?subject=Consulta',
    );
    expect(panel.getByRole('link', { name: 'info@energycomgas.com' })).toHaveAttribute(
      'href',
      'mailto:info@energycomgas.com',
    );
    expect(panel.getByRole('link', { name: 'política de privacidad' })).toHaveAttribute(
      'href',
      '/privacy',
    );
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: '+53 5 341 6335' })).toHaveAttribute(
      'href',
      'tel:+5353416335',
    );
  });

  it('enlaza a las preguntas frecuentes y a quejas y sugerencias', () => {
    renderWithProviders(<Contact />);

    expect(screen.getByRole('link', { name: 'Preguntas frecuentes' })).toHaveAttribute(
      'href',
      '/faq',
    );
    expect(screen.getByRole('link', { name: 'Quejas y sugerencias' })).toHaveAttribute(
      'href',
      '/complaints',
    );
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<Contact />, { language: 'en' });

    expect(screen.getByRole('heading', { level: 1, name: 'Contact' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Write an email' })).toHaveAttribute(
      'href',
      'mailto:info@energycomgas.com?subject=Question',
    );
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Contact />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
