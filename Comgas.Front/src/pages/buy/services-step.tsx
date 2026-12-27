import { ArrowRight, Info } from 'lucide-react';
import { useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Button } from 'components/button';
import { QuantityStepper } from 'components/quantity-stepper';
import { routes } from 'constants/routes';
import type { PurchaseOption, PurchaseOptions } from 'interfaces/catalog';
import { formatDay, formatMoney, localized } from 'libs/format';
import { withNext } from 'libs/next-path';

import styles from './buy.module.css';

interface ServicesStepProps {
  /** Sin sesión no se sabe si ya tiene cilindros: para recargar hay que entrar. */
  isGuest: boolean;
  options: PurchaseOptions;
  lines: Record<string, number>;
  /** Los agotados en todos los puntos y el primer día que vuelven en alguno, si se sabe. */
  soldOut: Map<string, string | undefined>;
  onChange: (productId: string, quantity: number) => void;
  onContinue: () => void;
}

/** Por qué no se puede comprar un servicio ahora (máximo 0). */
const unavailableKey = (option: PurchaseOption) =>
  option.type === 'refill' ? 'buyPage.services.noCylinders' : 'buyPage.services.unavailable';

/** Paso 1: solo lo que el cliente puede comprar, con su máximo. */
export const ServicesStep = ({
  isGuest,
  options,
  lines,
  soldOut,
  onChange,
  onContinue,
}: ServicesStepProps) => {
  const { t, i18n } = useTranslation();
  const [showError, setShowError] = useState(false);
  const hasItems = Object.values(lines).some((quantity) => quantity > 0);

  const submit = () => {
    if (!hasItems) {
      setShowError(true);
    } else {
      onContinue();
    }
  };

  return (
    <form
      className={styles.stepForm}
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <ul className={styles.options}>
        {options.options.map((option) => {
          const name = localized(option.name, i18n.language);
          const quantity = lines[option.productId] ?? 0;
          const available = option.maxQuantity > 0;
          const backOn = soldOut.get(option.productId);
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
                    {t(`products.items.${option.slug}.priceUnit`, '')}
                  </span>
                </p>
                <p className={styles.muted}>
                  {isGuest && option.type === 'refill' ? (
                    <Trans
                      i18nKey="buyPage.services.guestRefill"
                      components={{
                        login: (
                          <Link
                            to={withNext(routes.login, `${routes.buy}?product=${option.slug}`)}
                          />
                        ),
                      }}
                    />
                  ) : !available ? (
                    t(
                      !soldOut.has(option.productId)
                        ? unavailableKey(option)
                        : backOn
                          ? 'buyPage.services.soldOutUntil'
                          : 'buyPage.services.soldOut',
                      { date: backOn && formatDay(backOn, i18n.language) },
                    )
                  ) : option.type === 'newCylinder' ? (
                    t('buyPage.services.newCylinderHint', { limit: option.maxQuantity })
                  ) : option.type === 'refill' ? (
                    t('buyPage.services.refillHint', { count: option.maxQuantity })
                  ) : (
                    t(`products.items.${option.slug}.audience`, '')
                  )}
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
        <Button type="submit" iconEnd={<ArrowRight aria-hidden="true" size={18} />}>
          {t('buyPage.continue')}
        </Button>
      </div>
    </form>
  );
};
