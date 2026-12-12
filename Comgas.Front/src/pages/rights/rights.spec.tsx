import { screen } from '@testing-library/react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Rights } from './rights';

describe('Rights', () => {
  it('muestra deberes y derechos de la empresa y de los clientes', () => {
    renderWithProviders(<Rights />);

    expect(screen.getByRole('heading', { level: 2, name: 'La empresa' })).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 2, name: 'Los clientes' })).toBeInTheDocument();
    [
      'Deberes de la empresa',
      'Derechos de la empresa',
      'Derechos de los clientes',
      'Deberes de los clientes',
    ].forEach((name) =>
      expect(screen.getByRole('heading', { level: 3, name })).toBeInTheDocument(),
    );
  });

  it('usa el texto ajustado: el cilindro es del cliente y no hay visitas ni ciclos', () => {
    renderWithProviders(<Rights />);

    expect(document.body).not.toHaveTextContent(
      /propiedad de la empresa|ciclo de rotación|45 kg|tarifas oficiales|visitas/i,
    );
    expect(screen.getByText(/se sustituye sin coste/)).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Rights />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Rights and duties' }),
    ).toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });
});
