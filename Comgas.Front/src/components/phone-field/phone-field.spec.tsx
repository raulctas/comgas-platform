import { screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { useState } from 'react';

import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { PhoneField } from './phone-field';

const Form = ({ initial = '', country }: { initial?: string; country?: string }) => {
  const [value, setValue] = useState(initial);
  return (
    <>
      <PhoneField label="Teléfono" value={value} onChange={setValue} defaultCountry={country} />
      <output data-testid="value">{value}</output>
      <button type="button" onClick={() => setValue('+34600000000')}>
        Rellenar
      </button>
    </>
  );
};
const phone = () => screen.getByRole('textbox', { name: 'Teléfono' });
const prefix = () => screen.getByRole('combobox', { name: 'Prefijo del país' });
const value = () => screen.getByTestId('value').textContent;

describe('PhoneField', () => {
  it('por defecto es de Cuba: solo se escribe el número', async () => {
    renderWithProviders(<Form />);

    expect(prefix()).toHaveDisplayValue('Cuba (+53)');
    expect(phone()).toHaveAccessibleDescription('8 dígitos, por ejemplo 5 123 4567.');
    await userEvent.type(phone(), '5 123 4567');
    expect(value()).toBe('+5351234567');
    expect(phone()).toHaveValue('5 123 4567');
    await userEvent.clear(phone());
    expect(value()).toBe('');
  });

  it('al elegir otro país cambia el prefijo y se conserva el número', async () => {
    renderWithProviders(<Form />);

    await userEvent.type(phone(), '600000000');
    await userEvent.selectOptions(prefix(), 'España (+34)');
    expect(value()).toBe('+34600000000');
    expect(phone()).toHaveValue('600000000');
  });

  it('un número escrito entero deja el prefijo en su sitio al salir', async () => {
    renderWithProviders(<Form />);

    await userEvent.type(phone(), '0034 600 000 000');
    expect(value()).toBe('+34600000000');
    await userEvent.tab();
    expect(prefix()).toHaveValue('ES');
    expect(phone()).toHaveValue('600000000');
  });

  it('un prefijo suelto no cuenta como teléfono', async () => {
    renderWithProviders(<Form />);

    await userEvent.type(phone(), '+34');
    await userEvent.tab();
    expect(prefix()).toHaveValue('ES');
    expect(value()).toBe('');
  });

  it.each([
    ['+18095551234', 'DO', '8095551234'],
    ['+17865551234', 'US', '7865551234'],
    ['+819012345678', 'OTHER', '819012345678'],
    ['600 000 000', 'CU', '600 000 000'],
  ])('lee %s', (initial, country, text) => {
    renderWithProviders(<Form initial={initial} />);

    expect(prefix()).toHaveValue(country);
    expect(phone()).toHaveValue(text);
    expect(value()).toBe(initial);
  });

  it('empieza por el país que se le dice y sigue los cambios de fuera', async () => {
    renderWithProviders(<Form country="MX" />);

    expect(prefix()).toHaveValue('MX');
    await userEvent.click(screen.getByRole('button', { name: 'Rellenar' }));
    expect(prefix()).toHaveValue('ES');
    expect(phone()).toHaveValue('600000000');
  });

  it('no tiene problemas de accesibilidad', async () => {
    const { container } = renderWithProviders(<Form />);

    expect(await axe(container)).toHaveNoViolations();
  });
});
