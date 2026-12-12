import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { Breadcrumbs } from './breadcrumbs';

describe('Breadcrumbs', () => {
  it('enlaza los niveles superiores y marca la página actual', () => {
    renderWithProviders(
      <Breadcrumbs
        items={[
          { label: 'Inicio', to: '/' },
          { label: 'Servicios', to: '/products' },
          { label: 'Recarga' },
        ]}
      />,
    );

    expect(screen.getByRole('navigation', { name: 'Estás en' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Servicios' })).toHaveAttribute('href', '/products');
    expect(screen.getByText('Recarga')).toHaveAttribute('aria-current', 'page');
  });
});
