import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { DEMO_CUSTOMER } from 'data/demo-customer';
import { apiClient } from 'libs/api/api-client';
import { ApiError } from 'libs/api/api-error';
import { signInMockCustomer } from 'libs/api/mock/mock-routes';
import type { Schemas } from 'libs/api/schemas';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PersonForm } from './person-form';

const renderForm = async (language = 'es', user = DEMO_CUSTOMER) => {
  const onCreated = vi.fn();
  const result = renderWithProviders(<PersonForm user={user} onCreated={onCreated} />, {
    language,
  });
  await screen.findByRole('button', { name: /Continuar|Continue/ });
  return { ...result, onCreated };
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

describe('PersonForm', () => {
  beforeEach(() => signInMockCustomer());
  afterEach(() => vi.restoreAllMocks());

  it('«Soy yo» pone los datos de la cuenta y, al quitarlo, respeta lo escrito a mano', async () => {
    const user = userEvent.setup();
    await renderForm();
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
    await renderForm('es', { ...DEMO_CUSTOMER, countryId: 'CU', phone: null });

    expect(screen.getByRole('checkbox', { name: /Soy yo/ })).toBeChecked();
    expect(screen.getByRole('textbox', { name: /Nombre y apellidos/ })).toHaveValue(
      'Lucía Rodríguez',
    );
    expect(screen.getByRole('textbox', { name: /Teléfono/ })).toHaveValue('');
  });

  it('enviar vacío muestra los errores de cada campo', async () => {
    const user = userEvent.setup();
    await renderForm();

    await user.click(screen.getByRole('button', { name: 'Continuar' }));

    expect(await screen.findAllByText('Este campo es obligatorio.')).toHaveLength(5);
    expect(screen.getByText('Elige el municipio de tu domicilio.')).toBeInTheDocument();
    expect(
      screen.getByText('Tienes que aceptar las condiciones del contrato de servicio.'),
    ).toBeInTheDocument();
    expect(screen.getByRole('textbox', { name: /Nombre y apellidos/ })).toHaveFocus();
  });

  it('los datos de negocio solo aparecen, y son obligatorios, para negocios', async () => {
    const user = userEvent.setup();
    await renderForm();

    expect(screen.queryByRole('combobox', { name: /Tipo de negocio/ })).not.toBeInTheDocument();
    await user.click(screen.getByRole('radio', { name: /Negocio/ }));

    expect(
      screen.getByRole('group', { name: 'Persona de contacto del negocio' }),
    ).toBeInTheDocument();
    const type = screen.getByRole('combobox', { name: /Tipo de negocio/ });
    expect(
      within(type).getByRole('option', { name: 'Empresa 100 % extranjera' }),
    ).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findAllByText('Este campo es obligatorio.')).toHaveLength(8);
  });

  it('avisa de los puntos de entrega del municipio elegido', async () => {
    const user = userEvent.setup();
    await renderForm();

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
    await renderForm();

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
    await renderForm();
    const select = screen.getByRole('combobox', { name: /Provincia/ });
    await waitFor(() => expect(select).toBeEnabled());

    expect(within(select).getByRole('option', { name: 'Cienfuegos' })).toBeInTheDocument();
    expect(within(select).queryByRole('option', { name: /Holguín/ })).not.toBeInTheDocument();
  });

  it('con datos válidos guarda a la persona en la cuenta y sigue con su contrato', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    const { onCreated } = await renderForm();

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
    await user.click(screen.getByRole('button', { name: 'Continuar' }));

    await waitFor(() =>
      expect(onCreated).toHaveBeenCalledWith(expect.stringMatching(/^CG-\d{4}-\d{6}-\d$/)),
    );
    expect(post).toHaveBeenCalledWith(
      '/contracts',
      expect.objectContaining({ languageCode: 'es', acceptsTerms: true }),
    );
  });

  it('si no se puede guardar, dice por qué y un reintento lleva la misma clave', async () => {
    const user = userEvent.setup();
    const post = vi
      .spyOn(apiClient, 'post')
      .mockRejectedValueOnce(new ApiError(400, { code: 'MunicipalityNotActive' }))
      .mockRejectedValueOnce(new ApiError(500));
    const { onCreated } = await renderForm('es', {
      ...DEMO_CUSTOMER,
      countryId: 'CU',
      phone: '+5351234567',
    });
    await user.type(screen.getByRole('textbox', { name: /Carné de identidad/ }), '85010112345');
    await chooseProvince(user, 'Cienfuegos');
    await chooseMunicipality(user, 'Abreus');
    await user.type(screen.getByRole('textbox', { name: /Dirección/ }), 'Calle Martí 12');
    await user.click(screen.getByRole('checkbox', { name: /condiciones del contrato/ }));
    await user.click(screen.getByRole('checkbox', { name: /política de privacidad/ }));

    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByText(/Todavía no entregamos en ese municipio/)).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Continuar' }));
    expect(await screen.findByText(/Ha fallado algo al enviar/)).toBeInTheDocument();

    const keys = post.mock.calls.map(
      ([, body]) => (body as Schemas['CreateContractCommand']).idempotencyKey,
    );
    expect(keys).toHaveLength(2);
    expect(keys[0]).toBe(keys[1]);
    expect(onCreated).not.toHaveBeenCalled();
  });

  it('se traduce al inglés', async () => {
    const user = userEvent.setup();
    await renderForm('en');

    expect(screen.getByRole('group', { name: 'Who gets the gas?' })).toBeInTheDocument();
    await user.type(screen.getByRole('textbox', { name: /ID card number/ }), '123');
    await user.click(screen.getByRole('button', { name: 'Continue' }));
    expect(
      await screen.findByText('The ID card number has 11 digits, with no spaces or letters.'),
    ).toBeInTheDocument();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const user = userEvent.setup();
    const { container } = await renderForm();
    await user.click(screen.getByRole('radio', { name: /Negocio/ }));
    await chooseProvince(user, 'Cienfuegos');

    expect(await axe(container)).toHaveNoViolations();
  });
});
