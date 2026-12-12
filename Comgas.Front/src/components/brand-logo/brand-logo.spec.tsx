import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { BrandLogo } from './brand-logo';

describe('BrandLogo', () => {
  it('enlaza a la portada con un nombre accesible', () => {
    renderWithProviders(<BrandLogo />);

    const link = screen.getByRole('link', { name: /COMGAS/ });
    expect(link).toHaveAttribute('href', '/');
    expect(link).toHaveAccessibleName('COMGAS Ir al inicio');
  });
});
