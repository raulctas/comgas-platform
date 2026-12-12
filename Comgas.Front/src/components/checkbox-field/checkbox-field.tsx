import { forwardRef, InputHTMLAttributes, ReactNode, useId } from 'react';
import { CircleAlert } from 'lucide-react';

import styles from './checkbox-field.module.css';

export type CheckboxFieldProps = Omit<
  InputHTMLAttributes<HTMLInputElement>,
  'type' | 'children'
> & {
  /** Texto junto a la casilla (ya traducido); puede llevar enlaces. */
  label: ReactNode;
  hint?: ReactNode;
  error?: ReactNode;
};

/** Casilla con su texto, ayuda y error (aceptaciones, comprobaciones de entrega...). */
export const CheckboxField = forwardRef<HTMLInputElement, CheckboxFieldProps>(
  ({ id, label, hint, error, className, ...rest }, ref) => {
    const generatedId = useId();
    const inputId = id ?? generatedId;
    const hintId = hint ? `${inputId}-hint` : undefined;
    const errorId = error ? `${inputId}-error` : undefined;
    const describedBy = [hintId, errorId].filter(Boolean).join(' ') || undefined;

    return (
      <div className={[styles.field, className].filter(Boolean).join(' ')}>
        <div className={styles.row}>
          <input
            ref={ref}
            id={inputId}
            type="checkbox"
            className={styles.checkbox}
            aria-invalid={error ? true : undefined}
            aria-describedby={describedBy}
            {...rest}
          />
          <label htmlFor={inputId} className={styles.label}>
            {label}
          </label>
        </div>
        {hint && (
          <p id={hintId} className={styles.hint}>
            {hint}
          </p>
        )}
        {error && (
          <p id={errorId} className={styles.error}>
            <CircleAlert aria-hidden="true" />
            <span>{error}</span>
          </p>
        )}
      </div>
    );
  },
);
CheckboxField.displayName = 'CheckboxField';
