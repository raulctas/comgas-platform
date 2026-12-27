import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PickupContacts } from './pickup-contacts';

const render = () => renderWithProviders(<PickupContacts />, { route: '/account/contacts' });
const card = (name: string) => screen.getByRole('heading', { name }).closest('li')!;

describe('PickupContacts', () => {
  beforeEach(() => {
    sessionStorage.clear();
    signInMockCustomer();
  });
  afterEach(() => vi.restoreAllMocks());

  it('lista a quienes pueden recoger, sin hablar de contratos', async () => {
    const { container } = render();

    expect(await screen.findByRole('heading', { name: 'María Pérez García' })).toBeInTheDocument();
    expect(card('Yamila Rodríguez López')).toHaveTextContent('90020223456');
    expect(container).not.toHaveTextContent(/contrato|CG-/i);
    expect(await axe(container)).toHaveNoViolations();
  });

  it('añade a una persona; un carné repetido se explica sin perder lo escrito', async () => {
    const user = userEvent.setup();
    render();
    await user.click(await screen.findByRole('button', { name: 'Añadir a una persona' }));

    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findAllByText('Este campo es obligatorio.')).toHaveLength(3);

    await user.type(screen.getByRole('textbox', { name: /Nombre/ }), 'Pedro Gómez');
    const nationalId = screen.getByRole('textbox', { name: /Carné/ });
    await user.type(nationalId, '85010112345');
    await user.type(screen.getByRole('textbox', { name: /Teléfono/ }), '+53 5 123 4567');
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    expect(await screen.findByText(/Ya tienes a una persona con ese carné/)).toBeInTheDocument();

    await user.clear(nationalId);
    await user.type(nationalId, '90010154321');
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    await waitFor(() => expect(card('Pedro Gómez')).toHaveTextContent('+5351234567'));
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();
  });

  it('corrige a una persona, o lo deja como estaba', async () => {
    const user = userEvent.setup();
    render();
    await user.click(await screen.findByRole('button', { name: 'Editar a María Pérez García' }));
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    expect(screen.queryByRole('textbox')).not.toBeInTheDocument();

    await user.click(screen.getByRole('button', { name: 'Editar a María Pérez García' }));
    const phone = screen.getByRole('textbox', { name: /Teléfono/ });
    expect(phone).toHaveValue('50000101');
    await user.clear(phone);
    await user.type(phone, '59999999');
    await user.click(screen.getByRole('button', { name: 'Guardar' }));
    await waitFor(() => expect(card('María Pérez García')).toHaveTextContent('+5359999999'));
  });

  it('borra solo tras confirmarlo; si falla, lo dice', async () => {
    const user = userEvent.setup();
    render();
    await user.click(await screen.findByRole('button', { name: 'Eliminar a María Pérez García' }));
    await user.click(screen.getByRole('button', { name: 'Cancelar' }));
    await user.click(screen.getByRole('button', { name: 'Eliminar a María Pérez García' }));
    expect(screen.getByText(/Sus pedidos ya hechos siguen igual/)).toBeInTheDocument();

    vi.spyOn(apiClient, 'delete').mockRejectedValueOnce(new ApiError(500));
    const confirm = within(card('María Pérez García')).getByRole('button', {
      name: 'Sí, eliminar',
    });
    await user.click(confirm);
    expect(await screen.findByText(/No hemos podido eliminar/)).toBeInTheDocument();
    await user.click(confirm);
    await waitFor(() =>
      expect(screen.queryByRole('heading', { name: 'María Pérez García' })).not.toBeInTheDocument(),
    );
  });

  it('avisa si no hay nadie o si la lista no se puede cargar', async () => {
    sessionStorage.setItem('comgas.mock-contacts', '[]');
    const { unmount } = render();
    expect(await screen.findByText(/Todavía no has añadido a nadie/)).toBeInTheDocument();
    unmount();

    const get = apiClient.get.bind(apiClient);
    vi.spyOn(apiClient, 'get').mockImplementation(((url: string, config?: object) =>
      url === '/accounts/me/contacts'
        ? Promise.reject(new ApiError(404))
        : get(url, config)) as typeof apiClient.get);
    render();
    expect(await screen.findByText(/No hemos podido cargar la lista/)).toBeInTheDocument();
  });
});
