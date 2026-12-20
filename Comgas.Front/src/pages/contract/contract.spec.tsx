import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { Route, Routes } from 'react-router-dom';

import { apiClient } from 'libs/api/api-client';
import { ContractCreated } from 'pages/contract-created';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Contract } from './contract';

const renderContract = (language = 'es') =>
  renderWithProviders(
    <Routes>
      <Route path="/contract" element={<Contract />} />
      <Route path="/contract/created" element={<ContractCreated />} />
    </Routes>,
    { route: '/contract', language },
  );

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
  it('enviar vacío muestra los errores de cada campo', async () => {
    const user = userEvent.setup();
    renderContract();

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
    renderContract();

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
    renderContract();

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
    renderContract();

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
    renderContract();
    const select = screen.getByRole('combobox', { name: /Provincia/ });
    await waitFor(() => expect(select).toBeEnabled());

    expect(within(select).getByRole('option', { name: 'Cienfuegos' })).toBeInTheDocument();
    expect(within(select).queryByRole('option', { name: /Holguín/ })).not.toBeInTheDocument();
  });

  it('con datos válidos pasa a la pantalla de demostración, sin número real ni llamada a la API', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    renderContract();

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
    expect(screen.getByRole('link', { name: 'Comprar ahora' })).toHaveAttribute('href', '/buy');
    expect(post).toHaveBeenCalledWith(
      '/contracts',
      expect.objectContaining({ languageCode: 'es', acceptsTerms: true }),
    );
  });

  it('se traduce al inglés', async () => {
    const user = userEvent.setup();
    renderContract('en');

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
    const { container } = renderContract();
    await user.click(screen.getByRole('radio', { name: /Negocio/ }));
    await chooseProvince(user, 'Cienfuegos');

    expect(await axe(container)).toHaveNoViolations();
  });
});
