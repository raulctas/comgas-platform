import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PanelLayout } from './panel-layout';

const renderLayout = () =>
  renderWithProviders(
    <Routes>
      <Route element={<PanelLayout />}>
        <Route path="/account" element={<h1>Contenido de la cuenta</h1>} />
      </Route>
      <Route path="/login" element={<h1>Acceso</h1>} />
    </Routes>,
    { route: '/account' },
  );

const admin = {
  userId: 'u-1',
  email: 'admin@comgas.example',
  fullName: 'Ana Admin',
  role: 'Administrator',
  isTwoFactorEnabled: true,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

describe('PanelLayout', () => {
  beforeEach(() => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(new ApiError(401));
  });
  afterEach(() => vi.restoreAllMocks());

  it('tiene su propia barra con la marca y el idioma, y el contenido', () => {
    renderLayout();

    expect(screen.getByRole('banner')).toHaveTextContent('Mi cuenta');
    expect(screen.getByRole('button', { name: /Español/ })).toBeInTheDocument();
    expect(screen.getByRole('main')).toHaveTextContent('Contenido de la cuenta');
  });

  it('no lleva el menú, los botones de compra ni el pie de la web pública', () => {
    renderLayout();

    expect(screen.queryByRole('button', { name: 'Menú' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Comprar' })).not.toBeInTheDocument();
    expect(screen.queryByRole('contentinfo')).not.toBeInTheDocument();
  });

  it('sin sesión, el icono de la cuenta lleva al acceso', async () => {
    renderLayout();

    expect(await screen.findByRole('link', { name: 'Acceder a mi cuenta' })).toHaveAttribute(
      'href',
      '/login',
    );
    expect(screen.queryByRole('button', { name: 'Cerrar sesión' })).not.toBeInTheDocument();
  });

  it('con sesión, el icono de la cuenta abre su menú y cierra la sesión', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: admin });
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue({ data: undefined });
    const { queryClient } = renderLayout();

    await user.click(await screen.findByRole('button', { name: 'Menú de la cuenta de Ana Admin' }));
    expect(screen.getByText('Administrador')).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mis datos' })).toHaveAttribute('href', '/account');
    await user.click(screen.getByRole('button', { name: 'Cerrar sesión' }));

    expect(remove).toHaveBeenCalledWith('/sessions/current');
    expect(queryClient.getQueryData(['accounts', 'me'])).toBeNull();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderLayout();

    expect(await axe(container)).toHaveNoViolations();
  });
});
