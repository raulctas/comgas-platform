import { capitalize, formatMoney, formatOpeningHours, formatWeekDays, maskName } from './format';

describe('formatMoney', () => {
  it('usa el formato del idioma y quita los decimales en importes redondos', () => {
    expect(formatMoney({ amount: 105, currency: 'USD' }, 'es')).toMatch(/^105\sUS\$$/);
    expect(formatMoney({ amount: 105, currency: 'USD' }, 'en')).toBe('$105');
    expect(formatMoney({ amount: 39.5, currency: 'USD' }, 'en')).toBe('$39.50');
  });
});

describe('formatWeekDays', () => {
  it('une los días seguidos en un intervalo y lista los sueltos', () => {
    expect(
      formatWeekDays(['monday', 'tuesday', 'wednesday', 'thursday', 'friday', 'saturday'], 'es'),
    ).toBe('lunes–sábado');
    expect(formatWeekDays(['thursday', 'monday'], 'es')).toBe('lunes y jueves');
    expect(formatWeekDays(['wednesday', 'friday'], 'en')).toBe('Wednesday and Friday');
  });
});

describe('formatOpeningHours', () => {
  it('agrupa los días con el mismo horario', () => {
    expect(
      formatOpeningHours(
        [
          { weekDay: 'monday', opensAt: '08:00', closesAt: '16:00' },
          { weekDay: 'tuesday', opensAt: '08:00', closesAt: '16:00' },
          { weekDay: 'saturday', opensAt: '08:00', closesAt: '12:00' },
        ],
        'es',
      ),
    ).toEqual([
      { days: 'lunes y martes', opensAt: '08:00', closesAt: '16:00' },
      { days: 'sábado', opensAt: '08:00', closesAt: '12:00' },
    ]);
  });
});

describe('capitalize', () => {
  it('pone la primera letra en mayúscula', () => {
    expect(capitalize('lunes y jueves', 'es')).toBe('Lunes y jueves');
  });
});

describe('maskName', () => {
  it('deja la inicial del nombre, el primer apellido y la inicial del segundo', () => {
    expect(maskName('María Pérez García')).toBe('M. Pérez G.');
    expect(maskName('  ana   lópez ')).toBe('A. lópez');
    expect(maskName('Yoandry')).toBe('Y.');
  });
});
