import { ChevronDown } from 'lucide-react';
import { forwardRef, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Field, FieldOwnProps, fieldStyles } from 'components/field';
import {
  countryOfPhone,
  type DialingCountry,
  dialingCode,
  dialingOptions,
  isDialingCountry,
  OTHER_COUNTRY,
} from 'constants/dialing-codes';

import styles from './phone-field.module.css';

interface PhoneFieldProps extends FieldOwnProps {
  /** El número completo, con prefijo (+5351234567), o vacío. */
  value: string;
  onChange: (value: string) => void;
  onBlur?: () => void;
  name?: string;
  autoComplete?: string;
  /** País del prefijo mientras no se elija otro; sin él, Cuba. */
  defaultCountry?: string | null;
}

interface PhoneState {
  /** El valor al que corresponden el país y el texto: si cambia por fuera, se vuelven a leer. */
  value: string;
  /** null: todavía el de por defecto. */
  country: DialingCountry | null;
  text: string;
}

const compact = (text: string) => text.replace(/[\s\-().]/g, '').replace(/^00/, '+');

const read = (value: string): PhoneState => {
  const phone = compact(value);
  if (!phone.startsWith('+')) {
    return { value, country: null, text: value };
  }
  const country = countryOfPhone(phone);
  return { value, country, text: phone.slice(1 + dialingCode(country).length) };
};

const write = (country: DialingCountry, text: string) => {
  const number = compact(text);
  return !number || number.startsWith('+') ? number : `+${dialingCode(country)}${number}`;
};

/**
 * Teléfono con el prefijo del país aparte. También se puede pegar o escribir el número
 * entero (+34 600 000 000): al salir del campo, el prefijo pasa a su sitio.
 */
export const PhoneField = forwardRef<HTMLInputElement, PhoneFieldProps>(
  (
    {
      value,
      onChange,
      onBlur,
      name,
      autoComplete = 'off',
      defaultCountry,
      hint,
      required,
      ...field
    },
    ref,
  ) => {
    const { t, i18n } = useTranslation();
    const [stored, setState] = useState(() => read(value));
    const state = stored.value === value ? stored : read(value);
    const country = state.country ?? (isDialingCountry(defaultCountry) ? defaultCountry : 'CU');
    const isCuba = country === 'CU';
    const example = isCuba
      ? t('phoneField.cubaHint')
      : country === OTHER_COUNTRY && t('phoneField.otherHint');

    const change = (nextCountry: DialingCountry, text: string) => {
      const next = write(nextCountry, text);
      setState({ value: next, country: nextCountry, text });
      onChange(next);
    };

    return (
      <Field
        {...field}
        required={required}
        hint={[hint, example].filter(Boolean).join(' ') || undefined}
      >
        {({ inputId, describedBy, invalid }) => (
          <div className={styles.row}>
            <div className={styles.prefix}>
              {/* A la vista, solo el prefijo; la lista, encima y transparente, lleva los países. */}
              <span className={styles.code} aria-hidden="true">
                {country === OTHER_COUNTRY ? '+' : `${country} +${dialingCode(country)}`}
                <ChevronDown size={16} />
              </span>
              <select
                className={styles.select}
                aria-label={t('phoneField.prefix')}
                value={country}
                onChange={(event) => change(event.target.value as DialingCountry, state.text)}
              >
                {dialingOptions(i18n.language, t('phoneField.other')).map((option) => (
                  <option key={option.value} value={option.value}>
                    {option.label}
                  </option>
                ))}
              </select>
            </div>
            <input
              ref={ref}
              id={inputId}
              name={name}
              type="tel"
              className={fieldStyles.control}
              autoComplete={autoComplete}
              maxLength={25}
              // Solo cuenta en los formularios con la validación del navegador.
              pattern={
                compact(state.text).startsWith('+')
                  ? undefined
                  : `(\\D*\\d){${isCuba ? '8' : '6,14'}}\\D*`
              }
              title={isCuba ? t('phoneField.cubaHint') : undefined}
              required={required}
              aria-invalid={invalid || undefined}
              aria-describedby={describedBy}
              value={state.text}
              onChange={(event) => change(country, event.target.value)}
              onBlur={() => {
                if (compact(state.text).startsWith('+')) {
                  const entered = read(value);
                  change(entered.country ?? country, entered.text);
                }
                onBlur?.();
              }}
            />
          </div>
        )}
      </Field>
    );
  },
);
PhoneField.displayName = 'PhoneField';
