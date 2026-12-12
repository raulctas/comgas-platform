import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { EmptyState } from './empty-state';

describe('EmptyState', () => {
  it('muestra título, texto y acción', () => {
    renderWithProviders(
      <EmptyState
        title="Sin puntos de entrega"
        text="Todavía no hay puntos en este municipio."
        action={<a href="/contact">Contactar</a>}
      />,
    );

    expect(screen.getByText('Sin puntos de entrega')).toBeInTheDocument();
    expect(screen.getByText('Todavía no hay puntos en este municipio.')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Contactar' })).toBeInTheDocument();
  });
});
