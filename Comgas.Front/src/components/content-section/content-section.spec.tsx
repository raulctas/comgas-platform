import { screen, within } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { ContentSection } from './content-section';

describe('ContentSection', () => {
  it('pinta título, párrafos y una lista numerada con etiquetas', () => {
    renderWithProviders(
      <ContentSection
        id="pasos"
        ordered
        content={{
          title: 'Pasos',
          text: ['Antes de empezar.'],
          items: [{ label: 'Cierra:', text: 'todo.' }, 'Abre el gas.'],
          after: ['Listo.'],
        }}
      />,
    );

    const section = screen.getByRole('region', { name: 'Pasos' });
    expect(within(section).getByText('Antes de empezar.')).toBeInTheDocument();
    const list = within(section).getByRole('list');
    expect(list.tagName).toBe('OL');
    expect(within(list).getByText('Cierra:').tagName).toBe('STRONG');
    expect(within(section).getByText('Listo.')).toBeInTheDocument();
  });
});
