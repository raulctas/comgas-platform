import { forwardRef, TextareaHTMLAttributes } from 'react';

import { Field, FieldOwnProps, fieldStyles } from 'components/field';

import styles from './textarea-field.module.css';

export type TextareaFieldProps = Omit<TextareaHTMLAttributes<HTMLTextAreaElement>, 'children'> &
  FieldOwnProps;

/** Texto de varias líneas con etiqueta, ayuda y error. */
export const TextareaField = forwardRef<HTMLTextAreaElement, TextareaFieldProps>(
  ({ id, label, hint, error, required, hideLabel, className, rows = 4, ...rest }, ref) => (
    <Field
      id={id}
      label={label}
      hint={hint}
      error={error}
      required={required}
      hideLabel={hideLabel}
    >
      {({ inputId, describedBy, invalid }) => (
        <textarea
          ref={ref}
          id={inputId}
          rows={rows}
          className={[fieldStyles.control, styles.textarea, className].filter(Boolean).join(' ')}
          required={required}
          aria-invalid={invalid || undefined}
          aria-describedby={describedBy}
          {...rest}
        />
      )}
    </Field>
  ),
);
TextareaField.displayName = 'TextareaField';
