import { forwardRef, SelectHTMLAttributes } from 'react';
import { ChevronDown } from 'lucide-react';

import { Field, FieldOwnProps, fieldStyles } from 'components/field';

import styles from './select-field.module.css';

export interface SelectOption {
  value: string;
  label: string;
  disabled?: boolean;
}

export type SelectFieldProps = Omit<SelectHTMLAttributes<HTMLSelectElement>, 'children'> &
  FieldOwnProps & {
    options: SelectOption[];
    /** Primera opción vacía (por ejemplo, «Elige una provincia»). */
    placeholder?: string;
  };

/** Lista desplegable nativa (accesible y cómoda en móvil) con etiqueta, ayuda y error. */
export const SelectField = forwardRef<HTMLSelectElement, SelectFieldProps>(
  (
    { id, label, hint, error, required, hideLabel, className, options, placeholder, ...rest },
    ref,
  ) => (
    <Field
      id={id}
      label={label}
      hint={hint}
      error={error}
      required={required}
      hideLabel={hideLabel}
    >
      {({ inputId, describedBy, invalid }) => (
        <div className={styles.wrapper}>
          <select
            ref={ref}
            id={inputId}
            className={[fieldStyles.control, styles.select, className].filter(Boolean).join(' ')}
            required={required}
            aria-invalid={invalid || undefined}
            aria-describedby={describedBy}
            {...rest}
          >
            {placeholder !== undefined && <option value="">{placeholder}</option>}
            {options.map((option) => (
              <option key={option.value} value={option.value} disabled={option.disabled}>
                {option.label}
              </option>
            ))}
          </select>
          <ChevronDown className={styles.chevron} aria-hidden="true" />
        </div>
      )}
    </Field>
  ),
);
SelectField.displayName = 'SelectField';
