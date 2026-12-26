import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { ProductImage } from './product-image';

describe('ProductImage', () => {
  it.each([
    ['newCylinder', 'Cilindro azul de 10 kg con precinto naranja'],
    ['refill', 'Cilindro vacío que se cambia por uno lleno'],
    ['installationModule', 'Regulador, manguera y dos abrazaderas'],
  ] as const)('%s: imagen descrita y en dos tamaños', (type, alt) => {
    renderWithProviders(<ProductImage type={type} slug="modulo-instalacion" />);

    const image = screen.getByRole('img', { name: alt });
    expect(image.getAttribute('srcset')).toMatch(/ 600w, .* 1200w$/);
    expect(image).toHaveAttribute('loading', 'lazy');
  });

  it('un accesorio que aún no tiene foto lleva un dibujo', () => {
    const { container } = renderWithProviders(
      <ProductImage type="installationModule" slug="manguera" />,
    );
    expect(screen.queryByRole('img')).not.toBeInTheDocument();
    expect(container.querySelector('svg')).toBeInTheDocument();
  });
});
