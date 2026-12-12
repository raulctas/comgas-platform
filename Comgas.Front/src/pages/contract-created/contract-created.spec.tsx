import { screen } from '@testing-library/react';
import { Route, Routes } from 'react-router-dom';

import { renderWithProviders } from 'test/test-utils';

import { ContractCreated } from './contract-created';

describe('ContractCreated', () => {
  it('sin datos del formulario (recarga o enlace directo) vuelve al formulario', () => {
    renderWithProviders(
      <Routes>
        <Route path="/contract" element={<h1>Formulario</h1>} />
        <Route path="/contract/created" element={<ContractCreated />} />
      </Routes>,
      { route: '/contract/created' },
    );

    expect(screen.getByRole('heading', { name: 'Formulario' })).toBeInTheDocument();
  });
});
