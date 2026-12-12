import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { ProductImage } from './product-image';

describe('ProductImage', () => {
  it.each(['newCylinder', 'refill', 'installationModule'] as const)(
    'la ilustración de %s se marca como imagen ilustrativa',
    (type) => {
      const { container } = renderWithProviders(<ProductImage type={type} />);

      expect(screen.getByText('Imagen ilustrativa')).toBeInTheDocument();
      expect(container.querySelector('svg')).toHaveAttribute('aria-hidden', 'true');
    },
  );
});
