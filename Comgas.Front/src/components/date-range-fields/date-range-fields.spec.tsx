import { useState } from 'react';
import { fireEvent, screen } from '@testing-library/react';

import { addDays, type DateRange } from 'libs/date-range';
import { todayInCuba } from 'libs/format';
import { axe } from 'test/axe';
import { renderWithProviders } from 'test/test-utils';

import { DateRangeFields } from '.';

const january: DateRange = { from: '2026-01-01', to: '2026-01-31' };

const show = (isOptional = false) => {
  const onChange = vi.fn();
  const Page = () => {
    const [range, setRange] = useState(january);
    return (
      <>
        <DateRangeFields
          value={range}
          isOptional={isOptional}
          onChange={(next) => {
            onChange(next);
            setRange(next);
          }}
        />
        <button type="button" onClick={() => setRange({ from: '', to: '' })}>
          Quitar
        </button>
      </>
    );
  };
  return { onChange, ...renderWithProviders(<Page />) };
};

const from = () => screen.getByLabelText('Fecha de inicio');
const to = () => screen.getByLabelText('Fecha de fin');
const type = (field: HTMLElement, value: string) => fireEvent.change(field, { target: { value } });

describe('DateRangeFields', () => {
  it('avisa de cada fecha correcta', async () => {
    const { container, onChange } = show();
    type(from(), '2026-01-31');
    expect(onChange).toHaveBeenLastCalledWith({ from: '2026-01-31', to: '2026-01-31' });
    type(to(), todayInCuba());
    expect(onChange).toHaveBeenLastCalledWith({ from: '2026-01-31', to: todayInCuba() });
    expect(await axe(container)).toHaveNoViolations();
  });

  it('con una fecha mal dice qué falla y no cambia nada hasta que se corrige', () => {
    const { onChange } = show();
    type(from(), '2026-02-10');
    expect(to()).toHaveAccessibleDescription(/no puede ser anterior/);
    type(to(), addDays(todayInCuba(), 1));
    expect(to()).toHaveAccessibleDescription(/Elige un día entre el 1 ene 2020 y hoy/);
    type(to(), '');
    expect(to()).toHaveAccessibleDescription(/Elige una fecha/);
    expect(onChange).not.toHaveBeenCalled();

    type(to(), '2026-02-20');
    expect(onChange).toHaveBeenCalledWith({ from: '2026-02-10', to: '2026-02-20' });
    expect(to()).not.toHaveAccessibleDescription();
  });

  it('si son opcionales se pueden vaciar, pero no a medio escribir', () => {
    const { onChange } = show(true);
    Object.defineProperty(from(), 'validity', {
      value: { badInput: true },
      configurable: true,
    });
    type(from(), '');
    expect(onChange).not.toHaveBeenCalled();

    type(to(), '');
    expect(onChange).toHaveBeenCalledWith({ from: '', to: '' });
  });

  it('muestra las fechas nuevas si se cambian desde fuera', () => {
    show(true);
    fireEvent.click(screen.getByRole('button', { name: 'Quitar' }));
    expect(from()).toHaveValue('');
    expect(to()).toHaveValue('');
  });
});
