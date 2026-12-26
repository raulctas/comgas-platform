import { screen } from '@testing-library/react';

import type { Product } from 'interfaces/catalog';
import { renderWithProviders } from 'test/test-utils';

import { ProductCard } from './product-card';

const refill: Product = {
  id: 'p2',
  slug: 'recarga-10kg',
  name: { es: 'Recarga de 10 kg', en: '10 kg refill' },
  description: { es: 'Gas', en: 'Gas' },
  type: 'refill',
  weightKilograms: 10,
  price: { amount: 39, currency: 'USD' },
};

describe('ProductCard', () => {
  it('muestra el nombre enlazado, para quién es y el precio', () => {
    renderWithProviders(<ProductCard product={refill} to="/products/recarga-10kg" />);

    expect(screen.getByRole('heading', { level: 3, name: 'Recarga de 10 kg' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Recarga de 10 kg' })).toHaveAttribute(
      'href',
      '/products/recarga-10kg',
    );
    expect(screen.getByText('Para quien ya tiene cilindro propio.')).toBeInTheDocument();
    expect(screen.getByText(/^39\sUS\$$/)).toBeInTheDocument();
    expect(screen.getByText('por recarga')).toBeInTheDocument();
  });

  it('formatea el precio en inglés', () => {
    renderWithProviders(
      <ProductCard product={refill} to="/products/recarga-10kg" headingLevel={2} />,
      {
        language: 'en',
      },
    );

    expect(screen.getByRole('heading', { level: 2, name: '10 kg refill' })).toBeInTheDocument();
    expect(screen.getByText('$39')).toBeInTheDocument();
  });
});
