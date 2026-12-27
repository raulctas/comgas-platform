import type { LocalizedText, Money, OpeningHour, WeekDay } from 'interfaces/catalog';

const WEEK: WeekDay[] = [
  'monday',
  'tuesday',
  'wednesday',
  'thursday',
  'friday',
  'saturday',
  'sunday',
];

/** Lunes 5 de enero de 2026, para sacar los nombres de los días con Intl. */
const MONDAY = Date.UTC(2026, 0, 5, 12);

/** El texto en el idioma de la web. */
export const localized = ({ es, en }: LocalizedText, language: string) =>
  language.startsWith('en') ? en : es;

/** Importe con el formato del idioma: "105 US$" en español, "$105" en inglés. */
export const formatMoney = ({ amount, currency }: Money, language: string) =>
  new Intl.NumberFormat(language, {
    style: 'currency',
    currency,
    minimumFractionDigits: Number.isInteger(amount) ? 0 : 2,
  }).format(amount);

/** Fecha y hora en la hora de Cuba, donde están los puntos de entrega: "20 dic 2026, 18:05". */
export const formatDateTime = (iso: string, language: string) =>
  new Intl.DateTimeFormat(language, {
    dateStyle: 'medium',
    timeStyle: 'short',
    timeZone: 'America/Havana',
  }).format(new Date(iso));

/** Fecha en la hora de Cuba: "20 dic 2026". */
export const formatDate = (iso: string, language: string) =>
  new Intl.DateTimeFormat(language, { dateStyle: 'medium', timeZone: 'America/Havana' }).format(
    new Date(iso),
  );

/** Un día sin hora (`yyyy-MM-dd`): "5 ene 2027". */
export const formatDay = (day: string, language: string) =>
  formatDate(`${day}T17:00:00Z`, language);

/** Un día sin hora ni año (`yyyy-MM-dd`): "5 ene". */
export const formatShortDay = (day: string, language: string) =>
  new Intl.DateTimeFormat(language, { day: 'numeric', month: 'short', timeZone: 'UTC' }).format(
    new Date(day),
  );

/** El mes de un día (`yyyy-MM-dd`): "enero de 2027". */
export const formatMonth = (day: string, language: string) =>
  new Intl.DateTimeFormat(language, { month: 'long', year: 'numeric', timeZone: 'UTC' }).format(
    new Date(day),
  );

/** Hoy en Cuba, `yyyy-MM-dd`. */
export const todayInCuba = () =>
  new Intl.DateTimeFormat('en-CA', { timeZone: 'America/Havana' }).format(new Date());

/** Nombre del día en el idioma ("lunes", "Monday"). */
export const formatWeekDay = (weekDay: WeekDay, language: string) =>
  new Intl.DateTimeFormat(language, { weekday: 'long', timeZone: 'UTC' }).format(
    MONDAY + WEEK.indexOf(weekDay) * 86_400_000,
  );

/**
 * Días seguidos como intervalo ("lunes–sábado") y sueltos como lista
 * ("lunes y jueves"), en el orden de la semana.
 */
export const formatWeekDays = (weekDays: WeekDay[], language: string) => {
  const indexes = [...new Set(weekDays.map((day) => WEEK.indexOf(day)))].sort((a, b) => a - b);
  const groups: number[][] = [];
  indexes.forEach((index) => {
    const last = groups[groups.length - 1];
    if (last && index === last[last.length - 1] + 1) {
      last.push(index);
    } else {
      groups.push([index]);
    }
  });
  const parts = groups.flatMap((group) =>
    group.length >= 3
      ? [
          `${formatWeekDay(WEEK[group[0]], language)}–${formatWeekDay(WEEK[group[group.length - 1]], language)}`,
        ]
      : group.map((index) => formatWeekDay(WEEK[index], language)),
  );
  return new Intl.ListFormat(language, { type: 'conjunction' }).format(parts);
};

export interface OpeningHoursLine {
  days: string;
  opensAt: string;
  closesAt: string;
}

/** Agrupa los días con el mismo horario: [{ days: "lunes y jueves", opensAt: "08:00", closesAt: "16:00" }]. */
export const formatOpeningHours = (
  openingHours: OpeningHour[],
  language: string,
): OpeningHoursLine[] => {
  const byHours = new Map<string, WeekDay[]>();
  openingHours.forEach(({ weekDay, opensAt, closesAt }) => {
    const key = `${opensAt}-${closesAt}`;
    byHours.set(key, [...(byHours.get(key) ?? []), weekDay]);
  });
  return [...byHours.entries()].map(([key, days]) => {
    const [opensAt, closesAt] = key.split('-');
    return { days: formatWeekDays(days, language), opensAt, closesAt };
  });
};

/** Primera letra en mayúscula, según el idioma. */
export const capitalize = (text: string, language: string) =>
  text.charAt(0).toLocaleUpperCase(language) + text.slice(1);

/** Nombre de un idioma en el idioma de la web, con mayúscula inicial: «Español», «Inglés». */
export const formatLanguage = (code: string, language: string) =>
  capitalize(new Intl.DisplayNames([language], { type: 'language' }).of(code) ?? code, language);

/**
 * Nombre enmascarado, como lo devuelve la API (ContractCreatedDto.holderMaskedName):
 * inicial del nombre, primer apellido y inicial del segundo. "María Pérez García" → "M. Pérez G.".
 */
export const maskName = (fullName: string) => {
  const parts = fullName.trim().split(/\s+/).filter(Boolean);
  if (parts.length === 0) {
    return '';
  }
  if (parts.length === 1) {
    return `${parts[0].charAt(0).toLocaleUpperCase()}.`;
  }
  const [first, firstSurname, ...rest] = parts;
  const second = rest.length > 0 ? ` ${rest[0].charAt(0).toLocaleUpperCase()}.` : '';
  return `${first.charAt(0).toLocaleUpperCase()}. ${firstSurname}${second}`;
};

/** Enlace para llamar a un número escrito con espacios o guiones. */
export const phoneHref = (phone: string) => `tel:${phone.replace(/[^\d+]/g, '')}`;
