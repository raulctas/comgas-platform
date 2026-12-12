import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { CheckboxField } from './checkbox-field';

describe('CheckboxField', () => {
  it('se marca al pulsar su texto', async () => {
    renderWithProviders(<CheckboxField label="Acepto las condiciones" />);

    const checkbox = screen.getByRole('checkbox', { name: 'Acepto las condiciones' });
    await userEvent.click(screen.getByText('Acepto las condiciones'));
    expect(checkbox).toBeChecked();
  });

  it('con error: lo marca y lo describe', async () => {
    const { container } = renderWithProviders(
      <CheckboxField label="Acepto la privacidad" error="Tienes que aceptarla para seguir" />,
    );

    const checkbox = screen.getByRole('checkbox', { name: 'Acepto la privacidad' });
    expect(checkbox).toHaveAttribute('aria-invalid', 'true');
    expect(checkbox).toHaveAccessibleDescription('Tienes que aceptarla para seguir');
    expect(await axe(container)).toHaveNoViolations();
  });
});
