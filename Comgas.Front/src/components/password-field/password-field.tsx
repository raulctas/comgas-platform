import { forwardRef, useState } from 'react';
import { Eye, EyeOff } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { Field, fieldStyles } from 'components/field';
import { TextFieldProps } from 'components/text-field';

import styles from './password-field.module.css';

export type PasswordFieldProps = Omit<TextFieldProps, 'type'>;

/** Campo de contraseña: empieza oculta y se puede ver con el botón del ojo. */
export const PasswordField = forwardRef<HTMLInputElement, PasswordFieldProps>(
  ({ id, label, hint, error, required, hideLabel, className, disabled, ...rest }, ref) => {
    const { t } = useTranslation();
    const [isVisible, setIsVisible] = useState(false);
    const Icon = isVisible ? EyeOff : Eye;

    return (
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
            <input
              ref={ref}
              id={inputId}
              type={isVisible ? 'text' : 'password'}
              className={[fieldStyles.control, styles.input, className].filter(Boolean).join(' ')}
              required={required}
              disabled={disabled}
              // A la vista es un campo de texto: que el móvil no la corrija ni ponga mayúsculas.
              autoCapitalize="none"
              autoCorrect="off"
              spellCheck={false}
              aria-invalid={invalid || undefined}
              aria-describedby={describedBy}
              {...rest}
            />
            <button
              type="button"
              className={styles.toggle}
              disabled={disabled}
              aria-label={t(isVisible ? 'common.hidePassword' : 'common.showPassword')}
              // Sin quitar el foco al campo: en el móvil se cerraría el teclado.
              onMouseDown={(event) => event.preventDefault()}
              onClick={() => setIsVisible((current) => !current)}
            >
              <Icon aria-hidden="true" size={20} />
            </button>
          </div>
        )}
      </Field>
    );
  },
);
PasswordField.displayName = 'PasswordField';
