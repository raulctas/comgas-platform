import { screen } from '@testing-library/react';

import { renderWithProviders } from 'test/test-utils';

import { Home } from './home';

describe('Home', () => {
  it('muestra el título traducido en español', () => {
    renderWithProviders(<Home />);

    expect(
      screen.getByRole('heading', {
        level: 1,
        name: 'Gas licuado para tu hogar o tu negocio en Cuba',
      }),
    ).toBeInTheDocument();
  });

  it('muestra el título en inglés', () => {
    renderWithProviders(<Home />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'LPG for your home or business in Cuba' }),
    ).toBeInTheDocument();
  });
});
