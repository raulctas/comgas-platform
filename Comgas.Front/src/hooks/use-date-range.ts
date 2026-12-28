import { useSearchParams } from 'react-router-dom';

import { type DateRange, isSelectableDay } from 'libs/date-range';

/** Las fechas de la dirección de la página (`from` y `to`); si faltan o están mal, las de siempre. */
export const useDateRange = (defaults: DateRange): DateRange => {
  const [params] = useSearchParams();
  const read = (key: keyof DateRange) => {
    const day = params.get(key) ?? '';
    return isSelectableDay(day) ? day : defaults[key];
  };
  const range = { from: read('from'), to: read('to') };
  return range.from && range.to && range.from > range.to ? defaults : range;
};
