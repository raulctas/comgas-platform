import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { apiClient } from 'libs/api/api-client';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Contact } from './contact';

const messageForm = () => within(screen.getByRole('region', { name: 'Escríbenos' }));
const complaintForm = () => within(screen.getByRole('region', { name: 'Quejas y sugerencias' }));

describe('Contact', () => {
  it('muestra los errores de formato junto a cada campo y no avisa de envío', async () => {
    const user = userEvent.setup();
    renderWithProviders(<Contact />);
    const form = messageForm();

    await user.type(form.getByRole('textbox', { name: /Nombre/ }), 'A');
    await user.type(form.getByRole('textbox', { name: /Mensaje/ }), 'corto');
    await user.click(form.getByRole('button', { name: 'Enviar mensaje' }));

    expect(await form.findByText('Escribe al menos 2 caracteres.')).toBeInTheDocument();
    expect(
      form.getByText('Escribe un correo o un teléfono para poder responderte.'),
    ).toBeInTheDocument();
    expect(form.getByText('Escribe al menos 10 caracteres.')).toBeInTheDocument();
    expect(form.getByText('Tienes que aceptar la política de privacidad.')).toBeInTheDocument();
    expect(form.getByRole('textbox', { name: /Nombre/ })).toHaveAttribute('aria-invalid', 'true');
    expect(form.getByRole('textbox', { name: /Nombre/ })).toHaveFocus();
    expect(form.queryByText('El envío estará disponible muy pronto')).not.toBeInTheDocument();
  });

  it('con datos válidos avisa de que el envío llegará pronto, vacía el formulario y no llama a la API', async () => {
    const user = userEvent.setup();
    const post = vi.spyOn(apiClient, 'post');
    renderWithProviders(<Contact />);
    const form = messageForm();

    await user.type(form.getByRole('textbox', { name: /Nombre/ }), 'Ana Pérez');
    await user.type(form.getByRole('textbox', { name: /Teléfono/ }), '+53 5 123 4567');
    await user.type(
      form.getByRole('textbox', { name: /Mensaje/ }),
      '¿Abrís el punto de Cruces los sábados?',
    );
    await user.click(form.getByRole('checkbox', { name: /política de privacidad/ }));
    await user.click(form.getByRole('button', { name: 'Enviar mensaje' }));

    const notice = await form.findByText('El envío estará disponible muy pronto');
    expect(notice.closest('[tabindex="-1"]')).toHaveFocus();
    expect(form.getByText(/tu mensaje no se ha enviado ni guardado/)).toBeInTheDocument();
    expect(form.getByRole('textbox', { name: /Nombre/ })).toHaveValue('');
    expect(post).not.toHaveBeenCalled();
  });

  it('la queja valida el número de contrato y el código de reserva como la API', async () => {
    const user = userEvent.setup();
    renderWithProviders(<Contact />);
    const form = complaintForm();

    await user.type(form.getByRole('textbox', { name: /Número de contrato/ }), '12345');
    await user.type(form.getByRole('textbox', { name: /Código de reserva/ }), 'ABC');
    await user.click(form.getByRole('button', { name: 'Enviar' }));

    expect(
      await form.findByText('El número de contrato tiene este formato: CG-2027-000123-7.'),
    ).toBeInTheDocument();
    expect(form.getByText('El código de reserva tiene 10 letras y números.')).toBeInTheDocument();
    expect(form.getAllByText('Este campo es obligatorio.')).toHaveLength(3);
  });

  it('envía una sugerencia válida en modo demostración', async () => {
    const user = userEvent.setup();
    renderWithProviders(<Contact />);
    const form = complaintForm();

    await user.click(form.getByRole('radio', { name: 'Una sugerencia' }));
    await user.type(form.getByRole('textbox', { name: /Número de contrato/ }), 'cg-2027-000123-7');
    await user.type(form.getByRole('textbox', { name: /Nombre/ }), 'Ana Pérez');
    await user.type(form.getByRole('textbox', { name: /Correo/ }), 'ana@example.com');
    await user.type(
      form.getByRole('textbox', { name: /Cuéntanos/ }),
      'Estaría bien abrir el punto de Lajas también los sábados.',
    );
    await user.click(form.getByRole('checkbox', { name: /política de privacidad/ }));
    await user.click(form.getByRole('button', { name: 'Enviar' }));

    expect(await form.findByText('El envío estará disponible muy pronto')).toBeInTheDocument();
  });

  it('se traduce al inglés, también los errores', async () => {
    const user = userEvent.setup();
    renderWithProviders(<Contact />, { language: 'en' });

    expect(screen.getByRole('heading', { level: 1, name: 'Contact' })).toBeInTheDocument();
    const form = within(screen.getByRole('region', { name: 'Complaints and suggestions' }));
    await user.click(form.getByRole('button', { name: 'Send' }));

    expect(await form.findAllByText('This field is required.')).not.toHaveLength(0);
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Contact />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
