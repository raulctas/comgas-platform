import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { LoadError } from './load-error';

describe('LoadError', () => {
  it('explica el fallo y deja reintentar o ir al inicio', async () => {
    const { container } = renderWithProviders(<LoadError />);

    expect(
      screen.getByRole('heading', { level: 1, name: 'No hemos podido cargar la página' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Reintentar' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ir al inicio' })).toHaveAttribute('href', '/');
    expect(await axe(container)).toHaveNoViolations();
  });
});
