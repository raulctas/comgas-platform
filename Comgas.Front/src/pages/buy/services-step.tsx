import { ArrowRight, Info } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Button } from 'components/button';
import { QuantityStepper } from 'components/quantity-stepper';
import type { PurchaseOption, PurchaseOptions } from 'interfaces/catalog';
import { formatMoney } from 'libs/format';

import styles from './buy.module.css';

interface ServicesStepProps {
  options: PurchaseOptions;
  lines: Record<string, number>;
  onChange: (productId: string, quantity: number) => void;
  onContinue: () => void;
}

/** Por qué no se puede comprar un servicio ahora (máximo 0). */
const unavailableKey = (option: PurchaseOption) =>
  option.type === 'newCylinder'
    ? 'buyPage.services.newCylinderLimit'
    : option.type === 'refill'
      ? 'buyPage.services.noCylinders'
      : 'buyPage.services.unavailable';

/** Paso 2: solo lo que el contrato puede comprar, con su máximo. */
export const ServicesStep = ({ options, lines, onChange, onContinue }: ServicesStepProps) => {
  const { t, i18n } = useTranslation();
  const [showError, setShowError] = useState(false);
  const hasItems = Object.values(lines).some((quantity) => quantity > 0);

  return (
    <>
      <ul className={styles.options}>
        {options.options.map((option) => {
          const name = t(`products.items.${option.slug}.name`);
          const quantity = lines[option.productId] ?? 0;
          const available = option.maxQuantity > 0;
          return (
            <li
              key={option.productId}
              className={`${styles.option} ${available ? '' : styles.unavailable}`}
            >
              <div className={styles.optionText}>
                <h3 className={styles.optionName}>{name}</h3>
                <p className={styles.optionPrice}>
                  {formatMoney(option.price, i18n.language)}{' '}
                  <span className={styles.muted}>
                    {t(`products.items.${option.slug}.priceUnit`)}
                  </span>
                </p>
                <p className={styles.muted}>
                  {!available
                    ? t(unavailableKey(option), { count: options.heldCylinders })
                    : option.type === 'newCylinder'
                      ? t('buyPage.services.newCylinderHint', {
                          count: options.heldCylinders,
                          limit: options.heldCylinders + option.maxQuantity,
                        })
                      : option.type === 'refill'
                        ? t('buyPage.services.refillHint', { count: option.maxQuantity })
                        : t(`products.items.${option.slug}.audience`)}
                </p>
                {option.type === 'refill' && quantity > 0 && (
                  <p className={styles.refillNote}>
                    <Info aria-hidden="true" size={18} />
                    <span>{t('buyPage.services.refillNote')}</span>
                  </p>
                )}
              </div>
              <QuantityStepper
                label={name}
                value={quantity}
                max={option.maxQuantity}
                disabled={!available}
                onChange={(value) => {
                  setShowError(false);
                  onChange(option.productId, value);
                }}
              />
            </li>
          );
        })}
      </ul>

      {showError && !hasItems && (
        <p className={styles.stepError} role="alert">
          {t('buyPage.services.chooseOne')}
        </p>
      )}

      <div>
        <Button
          onClick={() => (hasItems ? onContinue() : setShowError(true))}
          iconEnd={<ArrowRight aria-hidden="true" size={18} />}
        >
          {t('buyPage.continue')}
        </Button>
      </div>
    </>
  );
};
