import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { SelectField } from './select-field';

const PROVINCES = [
  { value: 'cfg', label: 'Cienfuegos' },
  { value: 'ssp', label: 'Sancti Spíritus' },
];

describe('SelectField', () => {
  it('muestra la opción vacía y deja elegir', async () => {
    const onChange = vi.fn();
    renderWithProviders(
      <SelectField
        label="Provincia"
        placeholder="Elige una provincia"
        options={PROVINCES}
        onChange={onChange}
      />,
    );

    const select = screen.getByRole('combobox', { name: 'Provincia' });
    expect(select).toHaveDisplayValue('Elige una provincia');
    await userEvent.selectOptions(select, 'ssp');
    expect(select).toHaveValue('ssp');
    expect(onChange).toHaveBeenCalled();
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(
      <SelectField label="Provincia" options={PROVINCES} error="Elige una provincia" />,
    );

    expect(await axe(container)).toHaveNoViolations();
  });
});
