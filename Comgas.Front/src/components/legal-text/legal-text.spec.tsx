import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { LegalText } from './legal-text';
import { countPending } from './pending';

describe('LegalText', () => {
  it('marca los huecos pendientes y los anuncia a los lectores de pantalla', () => {
    const { container } = renderWithProviders(
      <LegalText text="RNC [[RNC]], domicilio en [[dirección]]." />,
    );

    expect(container.querySelectorAll('mark')).toHaveLength(2);
    expect(screen.getByText('Dato pendiente: RNC')).toBeInTheDocument();
  });

  it('cuenta los huecos', () => {
    expect(countPending('a [[x]] b [[y]]')).toBe(2);
    expect(countPending('sin huecos')).toBe(0);
  });
});
