import { screen, within } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Products } from './products';

describe('Products', () => {
  it('muestra los tres servicios con imagen, precio y enlace a su ficha', async () => {
    renderWithProviders(<Products />, { route: '/products' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Productos y servicios' }),
    ).toBeInTheDocument();
    const cards = await screen.findAllByRole('article');
    expect(cards).toHaveLength(3);
    expect(
      within(cards[0]).getByRole('heading', { level: 2, name: 'Cilindro nuevo con gas' }),
    ).toBeInTheDocument();
    expect(within(cards[0]).getByText('Imagen ilustrativa')).toBeInTheDocument();
    expect(within(cards[1]).getByText(/^39\sUS\$$/)).toBeInTheDocument();
    expect(within(cards[2]).getByRole('link', { name: 'Módulo de instalación' })).toHaveAttribute(
      'href',
      '/products/modulo-instalacion',
    );
  });

  it('tiene migas de pan y título de pestaña', () => {
    renderWithProviders(<Products />);

    expect(screen.getByRole('link', { name: 'Inicio' })).toHaveAttribute('href', '/');
    expect(document.title).toBe('Productos y servicios · COMGAS');
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Products />);
    await screen.findAllByRole('article');

    expect(await axe(container)).toHaveNoViolations();
  });
});
