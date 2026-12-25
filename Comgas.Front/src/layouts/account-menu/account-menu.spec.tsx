import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { AccountMenu } from './account-menu';

const manager = {
  userId: 'u-1',
  email: 'perucho@comgas.example',
  fullName: 'Perucho Pérez',
  role: 'Manager',
  isTwoFactorEnabled: false,
  twoFactorSetupRequired: false,
  languageCode: 'es',
};

describe('AccountMenu', () => {
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión, el icono lleva al acceso', async () => {
    vi.spyOn(apiClient, 'get').mockRejectedValue(new ApiError(401));
    renderWithProviders(<AccountMenu />);

    expect(await screen.findByRole('link', { name: 'Acceder a mi cuenta' })).toHaveAttribute(
      'href',
      '/login',
    );
  });

  it('con sesión muestra la inicial y el nombre, y abre Mi cuenta con las opciones del gestor', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
    renderWithProviders(<AccountMenu />);

    const trigger = await screen.findByRole('button', {
      name: 'Menú de la cuenta de Perucho Pérez',
    });
    expect(trigger).toHaveTextContent('PPerucho');
    await user.click(trigger);

    const dialog = screen.getByRole('dialog', { name: 'Mi cuenta' });
    expect(dialog).toHaveTextContent('perucho@comgas.example');
    expect(dialog).toHaveTextContent('Gestor');
    expect(screen.getByRole('heading', { name: 'Pedidos' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Inicio' })).toHaveAttribute(
      'href',
      '/account/dashboard',
    );
    expect(screen.getByRole('link', { name: 'Pedidos abiertos' })).toHaveAttribute(
      'href',
      '/account/orders',
    );
    expect(screen.getByRole('link', { name: 'Historial de pedidos' })).toHaveAttribute(
      'href',
      '/account/orders?tab=history',
    );
    expect(screen.getByRole('link', { name: 'Mis datos' })).toHaveAttribute('href', '/account');
    expect(screen.queryByRole('heading', { name: '¿Necesitas ayuda?' })).not.toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Mis clientes' })).toHaveAttribute(
      'href',
      '/account/customers',
    );
    expect(screen.queryByRole('link', { name: 'Gestores' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Productos y precios' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Puntos de entrega' })).not.toBeInTheDocument();
    expect(screen.queryByRole('link', { name: 'Para quién compro' })).not.toBeInTheDocument();

    await user.keyboard('{Escape}');
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();
    expect(trigger).toHaveFocus();
  });

  it('un cliente ve sus pedidos y su contrato; un administrador, también los gestores', async () => {
    const user = userEvent.setup();
    const get = vi
      .spyOn(apiClient, 'get')
      .mockResolvedValue({ data: { ...manager, role: 'Customer' } });
    const { unmount } = renderWithProviders(<AccountMenu />);

    await user.click(await screen.findByRole('button', { name: /Menú de la cuenta/ }));
    expect(screen.getByRole('link', { name: 'Mis pedidos' })).toHaveAttribute(
      'href',
      '/account/my-orders',
    );
    expect(screen.getByRole('link', { name: 'Para quién compro' })).toHaveAttribute(
      'href',
      '/account/contracts',
    );
    expect(screen.getByRole('link', { name: 'Contacto' })).toHaveAttribute('href', '/contact');
    unmount();

    get.mockResolvedValue({ data: { ...manager, role: 'Administrator' } });
    renderWithProviders(<AccountMenu />);
    await user.click(await screen.findByRole('button', { name: /Menú de la cuenta/ }));
    expect(screen.getByRole('link', { name: 'Pedidos abiertos' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Historial de pedidos' })).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Clientes' })).toHaveAttribute(
      'href',
      '/account/customers',
    );
    expect(screen.getByRole('link', { name: 'Productos y precios' })).toHaveAttribute(
      'href',
      '/account/products',
    );
    expect(screen.getByRole('link', { name: 'Puntos de entrega' })).toHaveAttribute(
      'href',
      '/account/pickup-points',
    );
    expect(screen.getByRole('link', { name: 'Municipios con servicio' })).toHaveAttribute(
      'href',
      '/account/municipalities',
    );
    expect(screen.getByRole('link', { name: 'Gestores' })).toHaveAttribute(
      'href',
      '/account/managers',
    );
    expect(screen.getByRole('heading', { name: 'Mi cuenta', level: 3 })).toBeInTheDocument();
    expect(screen.queryByRole('heading', { name: '¿Necesitas ayuda?' })).not.toBeInTheDocument();
  });

  it('se cierra con la X y cierra la sesión', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
    const remove = vi.spyOn(apiClient, 'delete').mockResolvedValue({ data: undefined });
    const { queryClient } = renderWithProviders(<AccountMenu />);

    await user.click(await screen.findByRole('button', { name: /Menú de la cuenta/ }));
    await user.click(screen.getAllByRole('button', { name: 'Cerrar' })[1]);
    expect(screen.queryByRole('dialog')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: /Menú de la cuenta/ }));
    await user.click(screen.getByRole('button', { name: 'Cerrar sesión' }));
    expect(remove).toHaveBeenCalledWith('/sessions/current');
    expect(queryClient.getQueryData(['accounts', 'me'])).toBeNull();
  });

  it('no tiene problemas de accesibilidad con el panel abierto', async () => {
    const user = userEvent.setup();
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: manager });
    const { container } = renderWithProviders(<AccountMenu />);

    await user.click(await screen.findByRole('button', { name: /Menú de la cuenta/ }));

    expect(await axe(container)).toHaveNoViolations();
  });
});
