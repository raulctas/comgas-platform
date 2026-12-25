import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { NotFound } from './not-found';

describe('NotFound', () => {
  it('muestra el aviso y un enlace a la portada', () => {
    renderWithProviders(<NotFound />, { route: '/no-existe' });

    expect(screen.getByRole('heading', { name: 'Página no encontrada' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ir al inicio' })).toHaveAttribute('href', '/');
  });

  it('pone el título de la pestaña', () => {
    renderWithProviders(<NotFound />);

    expect(document.title).toBe('Página no encontrada · Energy Comgas');
  });
});

describe('NotFound en inglés', () => {
  it('traduce el aviso y los enlaces sugeridos', () => {
    renderWithProviders(<NotFound />, { language: 'en' });

    expect(screen.getByRole('heading', { level: 1, name: 'Page not found' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Pickup points' })).toHaveAttribute(
      'href',
      '/pickup-points',
    );
  });
});
