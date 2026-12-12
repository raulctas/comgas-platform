import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { AboutUs } from './about-us';

describe('AboutUs', () => {
  it('presenta al vendedor y al prestador, con misión y visión', () => {
    renderWithProviders(<AboutUs />);

    expect(
      screen.getByRole('heading', { level: 2, name: 'ENERGY & COMGAS SRL' }),
    ).toBeInTheDocument();
    expect(screen.getByText('Vende y factura')).toBeInTheDocument();
    expect(screen.getByText('Energía que mueve el Caribe')).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 2, name: 'COMGAS SURL' })).toBeInTheDocument();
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
