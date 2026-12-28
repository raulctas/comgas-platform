import { Minus, Plus } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import styles from './quantity-stepper.module.css';

interface QuantityStepperProps {
  /** Qué se cuenta (ya traducido), para los nombres de los botones. */
  label: string;
  value: number;
  max: number;
  onChange: (value: number) => void;
  disabled?: boolean;
}

/** − número + con límites; el número se anuncia al cambiar. */
export const QuantityStepper = ({
  label,
  value,
  max,
  onChange,
  disabled = false,
}: QuantityStepperProps) => {
  const { t } = useTranslation();

  return (
    <div
      className={`${styles.stepper} ${disabled ? styles.disabled : ''}`}
      role="group"
      aria-label={label}
    >
      <button
        type="button"
        className={styles.button}
        aria-label={t('quantity.decrease', { label })}
        disabled={disabled || value <= 0}
        onClick={() => onChange(value - 1)}
      >
        <Minus aria-hidden="true" size={18} />
      </button>
      <output
        className={styles.value}
        aria-live="polite"
        aria-label={t('quantity.current', { label, count: value })}
      >
        {value}
      </output>
      <button
        type="button"
        className={styles.button}
        aria-label={t('quantity.increase', { label })}
        disabled={disabled || value >= max}
        onClick={() => onChange(value + 1)}
      >
        <Plus aria-hidden="true" size={18} />
      </button>
    </div>
  );
};
