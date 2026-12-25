import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Complaints } from './complaints';

describe('Complaints', () => {
  it('es una página propia con su título y enlaza a Contacto', () => {
    renderWithProviders(<Complaints />);

    expect(
      screen.getByRole('heading', { level: 1, name: 'Quejas y sugerencias' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Contacto' })).toHaveAttribute('href', '/contact');
  });

  it('abre un correo que ya pregunta por el pedido y por lo que ha pasado', () => {
    renderWithProviders(<Complaints />);

    const href = screen.getByRole('link', { name: 'Escribir un correo' }).getAttribute('href');
    const [address, query] = (href ?? '').split('?');
    expect(address).toBe('mailto:info@energycomgas.com');
    expect(query).not.toContain('+');
    const values = new URLSearchParams(query);
    expect(values.get('subject')).toBe('Queja o sugerencia');
    expect(values.get('body')).toBe(
      'Código del pedido (si es sobre uno):\r\n\r\nQué ha pasado o qué mejorarías:\r\n',
    );
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<Complaints />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Complaints and suggestions' }),
    ).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Complaints />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
