import { todayInCuba } from 'libs/format';

/** Dos días (`yyyy-MM-dd`), los dos incluidos; vacío, sin límite por ese lado. */
export interface DateRange {
  from: string;
  to: string;
}

/** El primer día que se puede elegir. */
export const FIRST_DAY = '2020-01-01';

export const addDays = (day: string, days: number) => {
  const date = new Date(day);
  date.setUTCDate(date.getUTCDate() + days);
  return date.toISOString().slice(0, 10);
};

/** El lunes de la semana de ese día. */
export const mondayOf = (day: string) => addDays(day, -((new Date(day).getUTCDay() + 6) % 7));

/** Los últimos días, con hoy. */
export const lastDays = (days: number): DateRange => {
  const to = todayInCuba();
  return { from: addDays(to, 1 - days), to };
};

/** Si es un día que existe, entre el primero y hoy. */
export const isSelectableDay = (day: string) =>
  /^\d{4}-\d{2}-\d{2}$/.test(day) &&
  !Number.isNaN(Date.parse(day)) &&
  addDays(day, 0) === day &&
  day >= FIRST_DAY &&
  day <= todayInCuba();
