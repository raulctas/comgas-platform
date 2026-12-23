import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { DEMO_CUSTOMER } from 'data/demo-customer';
import { apiClient } from 'libs/api/api-client';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import { ContractCreated } from 'pages/contract-created';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Contract } from './contract';

const renderContract = async (language = 'es', route = '/contract') => {
  const result = renderWithProviders(
    <Routes>
      <Route path="/contract" element={<Contract />} />
      <Route path="/contract/created" element={<ContractCreated />} />
    </Routes>,
    { route, language },
  );
  await screen.findByRole('button', { name: /Crear mi contrato|Create my contract/ });
  return result;
};

const chooseProvince = async (user: ReturnType<typeof userEvent.setup>, province: string) => {
  const select = screen.getByRole('combobox', { name: /Provincia/ });
  await waitFor(() => expect(select).toBeEnabled());
  await user.selectOptions(select, province);
};

const chooseMunicipality = async (
  user: ReturnType<typeof userEvent.setup>,
  municipality: string,
) => {
  const select = screen.getByRole('combobox', { name: /Municipio/ });
  await waitFor(() => expect(select).toBeEnabled());
  await user.selectOptions(select, municipality);
};

describe('Contract', () => {
  beforeEach(() => signInMockCustomer());
  afterEach(() => vi.restoreAllMocks());

  it('sin sesión pide la cuenta, y después vuelve al contrato', async () => {
    sessionStorage.clear();
    const { container } = renderWithProviders(
      <Routes>
        <Route path="/contract" element={<Contract />} />
      </Routes>,
      { route: '/contract?product=recarga-10kg' },
    );

    expect(await screen.findByText('Primero, crea tu cuenta')).toBeInTheDocument();
    const next = '?next=%2Fcontract%3Fproduct%3Drecarga-10kg';
    expect(screen.getByRole('link', { name: 'Crear una cuenta' })).toHaveAttribute(
      'href',
      `/signup${next}`,
    );
    expect(screen.getByRole('link', { name: 'Iniciar sesión' })).toHaveAttribute(
      'href',
      `/login${next}`,
    );
    expect(screen.queryByRole('button', { name: 'Crear mi contrato' })).not.toBeInTheDocument();
    expect(await axe(container)).toHaveNoViolations();
  });

  it('una cuenta de gestión no contrata', async () => {
    vi.spyOn(apiClient, 'get').mockResolvedValue({ data: { ...DEMO_CUSTOMER, role: 'Manager' } });
    renderWithProviders(<Contract />, { route: '/contract' });

    expect(await screen.findByText(/es para los clientes/)).toBeInTheDocument();
  });

  it('«Soy yo» pone los datos de la cuenta y, al quitarlo, respeta lo escrito a mano', async () => {
    const user = userEvent.setup();
    await renderContract();
    const isMe = screen.getByRole('checkbox', { name: /Soy yo/ });
    const name = screen.getByRole('textbox', { name: /Nombre y apellidos/ });
    const email = screen.getByRole('textbox', { name: /Correo/ });
    // Vive fuera de Cuba: lo normal es que contrate para un familiar.
    expect(isMe).not.toBeChecked();
    expect(name).toHaveValue('');

    await user.click(isMe);
    expect(name).toHaveValue('Lucía Rodríguez');
    expect(screen.getByRole('textbox', { name: /Teléfono/ })).toHaveValue('+34 600 000 000');
    expect(email).toHaveValue('cliente@example.com');

    await user.clear(email);
    await user.type(email, 'otra@example.com');
    await user.click(isMe);
    expect(name).toHaveValue('');
    expect(email).toHaveValue('otra@example.com');
  });

  it('quien vive en Cuba empieza con sus datos', async () => {
    const get = apiClient.get.bind(apiClient);
    vi.spyOn(apiClient, 'get').mockImplementation(((url: string, config?: object) =>
      url === '/accounts/me'
        ? Promise.resolve({ data: { ...DEMO_CUSTOMER, countryId: 'CU', phone: null } })
        : get(url, config)) as typeof apiClient.get);
    await renderContract();

    expect(screen.getByRole('checkbox', { name: /Soy yo/ })).toBeChecked();
    expect(screen.getByRole('textbox', { name: /Nombre y apellidos/ })).toHaveValue(
      'Lucía Rodríguez',
    );
    expect(screen.getByRole('textbox', { name: /Teléfono/ })).toHaveValue('');
  });

  it('enviar vacío muestra los errores de cada campo', async () => {
    const user = userEvent.setup();
    await renderContract();

    await user.click(screen.getByRole('button', { name: 'Crear mi contrato' }));

    expect(await screen.findAllByText('Este campo es obligatorio.')).toHaveLength(5);
    expect(screen.getByText('Elige el municipio de tu domicilio.')).toBeInTheDocument();
    expect(
      screen.getByText('Tienes que aceptar las condiciones del contrato de servicio.'),
    ).toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: /Nombre y apellidos/ })).toHaveFocus();
  });

  it('los datos de negocio solo aparecen, y son obligatorios, para negocios', async () => {
    const user = userEvent.setup();
    await renderContract();

    expect(screen.queryByRole('combobox', { name: /Tipo de negocio/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('radio', { name: /Negocio/ }));

    expect(
      screen.getByRole('group', { name: 'Persona de contacto del negocio' }),
    ).toBeInTheDocument();
    const type = screen.getByRole('combobox', { name: /Tipo de negocio/ });
    expect(
      within(type).getByRole('option', { name: 'Empresa 100 % extranjera' }),
    ).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Crear mi contrato' }));
    expect(await screen.findAllByText('Este campo es obligatorio.')).toHaveLength(8);
  });

  it('avisa de los puntos de entrega del municipio elegido', async () => {
    const user = userEvent.setup();
    await renderContract();

    await chooseProvince(user, 'Cienfuegos');
    await chooseMunicipality(user, 'Cruces');
    expect(await screen.findByText(/En Cruces hay 2 puntos de entrega/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Ver puntos' })).toHaveAttribute(
      'href',
      expect.stringContaining('municipality='),
    );
  });

  it('solo ofrece los municipios con punto de entrega, como exige la API', async () => {
    const user = userEvent.setup();
    await renderContract();

    await chooseProvince(user, 'La Habana');
    const select = screen.getByRole('combobox', { name: /Municipio/ });
    await waitFor(() =>
      expect(within(select).getByRole('option', { name: 'Boyeros' })).toBeInTheDocument(),
    );
    expect(within(select).queryByRole('option', { name: 'Playa' })).not.toBeInTheDocument();
    expect(
      screen.getByText('Solo aparecen los municipios donde ya hay un punto de entrega.'),
    ).toBeInTheDocument();
  });

  it('solo ofrece las provincias con servicio', async () => {
    await renderContract();
    const select = screen.getByRole('combobox', { name: /Provincia/ });
    await waitFor(() => expect(select).toBeEnabled());

    expect(within(select).getByRole('option', { name: 'Cienfuegos' })).toBeInTheDocument();
    expect(within(select).queryByRole('option', { name: /Holguín/ })).not.toBeInTheDocument();
  });

  it('con datos válidos crea el contrato y ofrece comprar para él, con el servicio que miraba', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    await renderContract('es', '/contract?product=cilindro-nuevo-10kg');

    await user.type(
      screen.getByRole('textbox', { name: /Nombre y apellidos/ }),
      'María Pérez García',
    );
    await user.type(screen.getByRole('textbox', { name: /Carné de identidad/ }), '85010112345');
    await user.type(screen.getByRole('textbox', { name: /Teléfono/ }), '+53 5 123 4567');
    await user.type(screen.getByRole('textbox', { name: /Correo/ }), 'maria@example.com');
    await chooseProvince(user, 'Cienfuegos');
    await chooseMunicipality(user, 'Abreus');
    await user.type(screen.getByRole('textbox', { name: /Dirección/ }), 'Calle Martí 12');
    await user.click(screen.getByRole('checkbox', { name: /condiciones del contrato/ }));
    await user.click(screen.getByRole('checkbox', { name: /política de privacidad/ }));
    await user.click(screen.getByRole('button', { name: 'Crear mi contrato' }));

    expect(
      await screen.findByRole('heading', { level: 1, name: 'Tu contrato está listo' }),
    ).toBeInTheDocument();
    expect(screen.getByText(/^CG-\d{4}-\d{6}-\d$/)).toBeInTheDocument();
    expect(screen.getByText('M. Pérez G.')).toBeInTheDocument();
    expect(screen.getByText('Abreus')).toBeInTheDocument();
    expect(screen.getByText(/maria@example.com/)).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Comprar ahora' })).toHaveAttribute(
      'href',
      expect.stringMatching(/^\/buy\?contract=CG-\d{4}-\d{6}-\d&product=cilindro-nuevo-10kg$/),
    );
    expect(post).toHaveBeenCalledWith(
      '/contracts',
      expect.objectContaining({ languageCode: 'es', acceptsTerms: true }),
    );
  });

  it('se traduce al inglés', async () => {
    const user = userEvent.setup();
    await renderContract('en');

    expect(
      screen.getByRole('heading', { level: 1, name: 'Get gas for your home or business' }),
    ).toBeInTheDocument();
    await user.type(screen.getByRole('textbox', { name: /ID card number/ }), '123');
    await user.click(screen.getByRole('button', { name: 'Create my contract' }));
    expect(
      await screen.findByText('The ID card number has 11 digits, with no spaces or letters.'),
    ).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const user = userEvent.setup();
    const { container } = await renderContract();
    await user.click(screen.getByRole('radio', { name: /Negocio/ }));
    await chooseProvince(user, 'Cienfuegos');

    expect(await axe(container)).toHaveNoViolations();
  });
});
