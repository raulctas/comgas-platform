import { screen, within } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { HowItWorks } from './how-it-works';

describe('HowItWorks', () => {
  it('explica los cuatro pasos, la política de envase y los límites', () => {
    renderWithProviders(<HowItWorks />);

    expect(screen.getByRole('heading', { level: 1, name: 'Cómo funciona' })).toBeInTheDocument();
    ['1. Crea tu cuenta', '2. Compra', '3. Después del pago', '4. Recoge en tu punto'].forEach(
      (name) => expect(screen.getByRole('heading', { level: 2, name })).toBeInTheDocument(),
    );
    const container = within(screen.getByRole('region', { name: 'Política de envase' }));
    expect(container.getByText(/el importe no se devuelve/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Comprar gas' })).toHaveAttribute('href', '/buy');
    expect(document.title).toBe('Cómo funciona · Energy Comgas');
  });

  it('se traduce al inglés', () => {
    renderWithProviders(<HowItWorks />, { language: 'en' });

    expect(screen.getByRole('heading', { level: 1, name: 'How it works' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Empty cylinder policy' })).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<HowItWorks />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
