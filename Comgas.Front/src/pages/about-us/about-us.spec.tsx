import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { AboutUs } from './about-us';

describe('AboutUs', () => {
  it('presenta la empresa con su misión y su visión, sin detalles societarios', () => {
    renderWithProviders(<AboutUs />);

    expect(screen.getByText(/^En ENERGY & COMGAS/)).toBeInTheDocument();
    expect(screen.queryByText(/SURL|Dominicana/)).not.toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Misión' })).toBeInTheDocument();
    expect(screen.getByText(/Garantizar el suministro confiable y seguro/)).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Visión' })).toBeInTheDocument();
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<AboutUs />, { language: 'en' });

    expect(screen.getByRole('heading', { level: 1, name: 'About us' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Mission' })).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<AboutUs />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
