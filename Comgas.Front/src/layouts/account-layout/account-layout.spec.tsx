import { screen } from '@testing-library/react';
import { Route, Routes } from 'react-router-dom';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { AccountLayout } from './account-layout';

const renderLayout = () =>
  renderWithProviders(
    <Routes>
      <Route element={<AccountLayout />}>
        <Route path="/login" element={<h1>Acceder</h1>} />
      </Route>
    </Routes>,
    { route: '/login' },
  );

describe('AccountLayout', () => {
  it('muestra la página con la marca, las ventajas de la cuenta, el idioma y la vuelta a la web', () => {
    renderLayout();

    expect(screen.getByRole('heading', { level: 1, name: 'Acceder' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: /Ir al inicio/ })).toHaveAttribute('href', '/');
    expect(screen.getByRole('link', { name: /Volver a la web/ })).toHaveAttribute('href', '/');
    expect(screen.getByRole('button', { name: /Español/ })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Política de privacidad' })).toBeInTheDocument();
    expect(
      screen.getByRole('complementary', { name: 'Ventajas de tener cuenta' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('heading', { name: 'Gestiona tus pedidos' })).toBeInTheDocument();
  });

  it('no lleva el menú, el buscador ni los botones de compra de la web pública', () => {
    renderLayout();

    expect(screen.queryByRole('button', { name: 'Menú' })).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Buscar en la web' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Comprar' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Contratar' })).not.toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderLayout();

    expect(await axe(container)).toHaveNoViolations();
  });
});
