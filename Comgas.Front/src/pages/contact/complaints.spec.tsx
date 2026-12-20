import { screen, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { Complaints } from './complaints';

const complaintForm = () =>
  within(screen.getByRole('region', { name: 'Envíanos tu queja o sugerencia' }));

describe('Complaints', () => {
  it('es una página propia con su título y enlaza a Contacto', () => {
    renderWithProviders(<Complaints />);

    expect(
      screen.getByRole('heading', { level: 1, name: 'Quejas y sugerencias' }),
    ).toBeInTheDocument();
    expect(screen.getByRole('link', { name: 'Contacto' })).toHaveAttribute('href', '/contact');
  });

  it('la queja valida el número de contrato y el código de reserva como la API', async () => {
    const user = userEvent.setup();
    renderWithProviders(<Complaints />);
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
    renderWithProviders(<Complaints />);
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
    renderWithProviders(<Complaints />, { language: 'en' });

    expect(
      screen.getByRole('heading', { level: 1, name: 'Complaints and suggestions' }),
    ).toBeInTheDocument();
    const form = within(
      screen.getByRole('region', { name: 'Send us your complaint or suggestion' }),
    );
    await user.click(form.getByRole('button', { name: 'Send' }));

    expect(await form.findAllByText('This field is required.')).not.toHaveLength(0);
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Complaints />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
