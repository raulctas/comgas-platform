import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { ProductImage } from './product-image';

describe('ProductImage', () => {
  it.each([
    ['newCylinder', 'Cilindro azul de 10 kg con precinto naranja'],
    ['refill', 'Cilindro vacío que se cambia por uno lleno'],
    ['installationModule', 'Regulador, manguera y dos abrazaderas'],
  ] as const)('%s: imagen descrita, en dos tamaños y marcada como ilustrativa', (type, alt) => {
    renderWithProviders(<ProductImage type={type} />);

    const image = screen.getByRole('img', { name: alt });
    expect(image.getAttribute('srcset')).toMatch(/ 600w, .* 1200w$/);
    expect(image).toHaveAttribute('loading', 'lazy');
    expect(screen.getByText('Imagen ilustrativa')).toBeInTheDocument();
  });
});
