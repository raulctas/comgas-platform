import { forwardRef, InputHTMLAttributes } from 'react';

import { Field, FieldOwnProps, fieldStyles } from 'components/field';

export type TextFieldProps = Omit<InputHTMLAttributes<HTMLInputElement>, 'children'> &
  FieldOwnProps;

/** Campo de texto de una línea con etiqueta, ayuda y error. */
export const TextField = forwardRef<HTMLInputElement, TextFieldProps>(
  ({ id, label, hint, error, required, hideLabel, className, type = 'text', ...rest }, ref) => (
    <Field
      id={id}
      label={label}
      hint={hint}
      error={error}
      required={required}
      hideLabel={hideLabel}
    >
      {({ inputId, describedBy, invalid }) => (
        <input
          ref={ref}
          id={inputId}
          type={type}
          className={[fieldStyles.control, className].filter(Boolean).join(' ')}
          required={required}
          aria-invalid={invalid || undefined}
          aria-describedby={describedBy}
          {...rest}
        />
      )}
    </Field>
  ),
);
TextField.displayName = 'TextField';
