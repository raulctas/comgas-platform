import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PasswordField } from './password-field';

describe('PasswordField', () => {
  it('empieza oculta, y el ojo la enseña y la vuelve a ocultar sin perder lo escrito', async () => {
    const user = userEvent.setup();
    renderWithProviders(<PasswordField label="Contraseña" />);
    const input = screen.getByLabelText('Contraseña');
    expect(input).toHaveAttribute('type', 'password');

    await user.type(input, 'secreta');
    await user.click(screen.getByRole('button', { name: 'Mostrar la contraseña' }));
    expect(input).toHaveAttribute('type', 'text');
    expect(input).toHaveValue('secreta');
    expect(input).toHaveFocus();

    await user.click(screen.getByRole('button', { name: 'Ocultar la contraseña' }));
    expect(input).toHaveAttribute('type', 'password');
  });

  it('el ojo se usa con el teclado y no envía el formulario', async () => {
    const user = userEvent.setup();
    const onSubmit = vi.fn();
    renderWithProviders(
      <form onSubmit={onSubmit}>
        <PasswordField label="Contraseña" />
      </form>,
    );

    await user.tab();
    await user.tab();
    await user.keyboard('{Enter}');
    expect(screen.getByLabelText('Contraseña')).toHaveAttribute('type', 'text');
    expect(onSubmit).not.toHaveBeenCalled();
  });

  it('no tiene problemas de accesibilidad, con ayuda y error', async () => {
    const { container } = renderWithProviders(
      <PasswordField label="Contraseña" hint="12 caracteres" error="Es corta" required />,
    );

    expect(screen.getByLabelText(/^Contraseña/)).toHaveAccessibleDescription(
      '12 caracteres Es corta',
    );
    expect(await axe(container)).toHaveNoViolations();
  });
});
