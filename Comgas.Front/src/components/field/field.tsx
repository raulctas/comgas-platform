import { ReactNode, useId } from 'react';
import { CircleAlert } from 'lucide-react';

import styles from './field.module.css';

export interface FieldOwnProps {
  /** Texto de la etiqueta (ya traducido). */
  label: ReactNode;
  /** Ayuda bajo el campo. */
  hint?: ReactNode;
  /** Mensaje de error (ya traducido); marca el campo como no válido. */
  error?: ReactNode;
  required?: boolean;
  /** Oculta la etiqueta a la vista (sigue para lectores de pantalla). */
  hideLabel?: boolean;
}

interface FieldIds {
  inputId: string;
  describedBy: string | undefined;
  invalid: boolean;
}

interface FieldProps extends FieldOwnProps {
  id?: string;
  children: (ids: FieldIds) => ReactNode;
}

/** Etiqueta, ayuda y error de un campo, con los atributos de accesibilidad enlazados. */
export const Field = ({ id, label, hint, error, required, hideLabel, children }: FieldProps) => {
  const generatedId = useId();
  const inputId = id ?? generatedId;
  const hintId = hint ? `${inputId}-hint` : undefined;
  const errorId = error ? `${inputId}-error` : undefined;
  const describedBy = [hintId, errorId].filter(Boolean).join(' ') || undefined;

  return (
    <div className={styles.field}>
      <label htmlFor={inputId} className={hideLabel ? 'visually-hidden' : styles.label}>
        {label}
        {required && (
          <span className={styles.required} aria-hidden="true">
            {' *'}
          </span>
        )}
      </label>
      {children({ inputId, describedBy, invalid: Boolean(error) })}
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
};
