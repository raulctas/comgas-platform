import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { BrandLogo } from './brand-logo';

describe('BrandLogo', () => {
  it('es una sola imagen con el nombre de la marca y enlaza a la portada', () => {
    const { container } = renderWithProviders(<BrandLogo />);

    const link = screen.getByRole('link', { name: 'Energy Comgas Ir al inicio' });
    expect(link).toHaveAttribute('href', '/');
    expect(screen.getByRole('img', { name: 'Energy Comgas' })).toHaveAttribute('height', '40');
    expect(container.querySelector('source')).toBeNull();
  });

  it('en la cabecera, en el móvil queda solo el símbolo', () => {
    const { container } = renderWithProviders(<BrandLogo tone="dark" compact />);

    expect(container.querySelector('source')).toHaveAttribute('media', '(width < 480px)');
  });

  it('en la página de acceso es más grande', () => {
    renderWithProviders(<BrandLogo size="lg" />);

    expect(screen.getByRole('img')).toHaveAttribute('height', '80');
  });
});
