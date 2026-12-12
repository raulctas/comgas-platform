import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { TextField } from './text-field';

describe('TextField', () => {
  it('enlaza la etiqueta con el campo y deja escribir', async () => {
    renderWithProviders(<TextField label="Nombre completo" />);

    const input = screen.getByLabelText('Nombre completo');
    await userEvent.type(input, 'Ana Pérez');
    expect(input).toHaveValue('Ana Pérez');
  });

  it('marca el campo obligatorio', () => {
    renderWithProviders(<TextField label="Carné de identidad" required />);

    expect(screen.getByRole('textbox', { name: /Carné de identidad/ })).toBeRequired();
  });

  it('con error: lo marca como no válido y lo describe junto con la ayuda', () => {
    renderWithProviders(
      <TextField label="Carné" hint="11 dígitos" error="El carné debe tener 11 dígitos" />,
    );

    const input = screen.getByRole('textbox', { name: 'Carné' });
    expect(input).toHaveAttribute('aria-invalid', 'true');
    expect(input).toHaveAccessibleDescription('11 dígitos El carné debe tener 11 dígitos');
  });

  it('sin error no marca aria-invalid', () => {
    renderWithProviders(<TextField label="Correo" type="email" />);

    expect(screen.getByRole('textbox', { name: 'Correo' })).not.toHaveAttribute('aria-invalid');
  });

  it('no tiene problemas de accesibilidad, también con error', async () => {
    const { container } = renderWithProviders(
      <>
        <TextField label="Teléfono" hint="Con prefijo +53" />
        <TextField label="Correo" error="Escribe un correo válido" required />
      </>,
    );

    expect(await axe(container)).toHaveNoViolations();
  });
});
