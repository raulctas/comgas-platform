import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { Card } from './card';

describe('Card', () => {
  it('usa el elemento indicado y sus variantes', () => {
    renderWithProviders(
      <Card as="article" padding="lg" tone="highlight" interactive aria-label="Recarga">
        Recarga de 10 kg
      </Card>,
    );

    const card = screen.getByRole('article', { name: 'Recarga' });
    expect(card).toHaveClass('card', 'lg', 'highlight', 'interactive');
    expect(card).toHaveTextContent('Recarga de 10 kg');
  });
});
