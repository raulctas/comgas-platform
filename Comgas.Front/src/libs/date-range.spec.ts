import { addDays, isSelectableDay, lastDays, mondayOf } from './date-range';
import { todayInCuba } from './format';

describe('fechas', () => {
  it('suma días y encuentra el lunes', () => {
    expect(addDays('2026-12-31', 1)).toBe('2027-01-01');
    expect(addDays('2026-03-01', -1)).toBe('2026-02-28');
    expect(mondayOf('2027-01-13')).toBe('2027-01-11');
    expect(mondayOf('2027-01-11')).toBe('2027-01-11');
    expect(mondayOf('2027-01-17')).toBe('2027-01-11');
  });

  it('los últimos días cuentan hoy', () => {
    const today = todayInCuba();
    expect(lastDays(7)).toEqual({ from: addDays(today, -6), to: today });
  });

  it('solo se eligen días que existen, de 2020 a hoy', () => {
    expect(isSelectableDay('2020-01-01')).toBe(true);
    expect(isSelectableDay(todayInCuba())).toBe(true);
    for (const day of ['', 'ayer', '2019-12-31', '2026-02-30', '2026-13-01', '0002-01-01']) {
      expect(isSelectableDay(day)).toBe(false);
    }
    expect(isSelectableDay(addDays(todayInCuba(), 1))).toBe(false);
  });
});
