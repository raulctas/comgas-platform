import { type ChangeEvent, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { TextField } from 'components/text-field';
import { type DateRange, FIRST_DAY, isSelectableDay } from 'libs/date-range';
import { formatDay, todayInCuba } from 'libs/format';

interface DateRangeFieldsProps {
  value: DateRange;
  /** Si se puede dejar alguna vacía, para no poner límite por ese lado. */
  isOptional?: boolean;
  /** Solo con fechas correctas: mientras no lo sean, se dice qué falla y no cambia nada. */
  onChange: (range: DateRange) => void;
}

/** Fecha de inicio y fecha de fin, para filtrar. Va dentro de PanelFilters. */
export const DateRangeFields = ({ value, isOptional = false, onChange }: DateRangeFieldsProps) => {
  const { t, i18n } = useTranslation();
  const [applied, setApplied] = useState(value);
  const [draft, setDraft] = useState(value);

  // Al volver atrás o quitar los filtros, los campos muestran lo que dice la dirección.
  if (applied.from !== value.from || applied.to !== value.to) {
    setApplied(value);
    setDraft(value);
  }

  const errorOf = (day: string) => {
    if (!day) return isOptional ? undefined : t('dates.required');
    return isSelectableDay(day)
      ? undefined
      : t('dates.outOfRange', { first: formatDay(FIRST_DAY, i18n.language) });
  };
  const errorsOf = ({ from, to }: DateRange) => ({
    from: errorOf(from),
    to: errorOf(to) ?? (from && to && from > to ? t('dates.order') : undefined),
  });
  const errors = errorsOf(draft);

  const change = (key: keyof DateRange) => (event: ChangeEvent<HTMLInputElement>) => {
    const next = { ...draft, [key]: event.target.value };
    const { from, to } = errorsOf(next);
    setDraft(next);
    // badInput: una fecha a medio escribir, que el navegador da como vacía.
    if (!from && !to && !event.target.validity.badInput) onChange(next);
  };

  return (
    <>
      {(['from', 'to'] as const).map((key) => (
        <TextField
          key={key}
          type="date"
          label={t(`dates.${key}`)}
          min={FIRST_DAY}
          max={todayInCuba()}
          value={draft[key]}
          error={errors[key]}
          onChange={change(key)}
        />
      ))}
    </>
  );
};
