import { zodResolver } from '@hookform/resolvers/zod';
import { ArrowRight, Info } from 'lucide-react';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Button } from 'components/button';
import { CheckboxField } from 'components/checkbox-field';
import { QuantityStepper } from 'components/quantity-stepper';
import { routes } from 'constants/routes';
import type { PurchaseOption, PurchaseOptions } from 'interfaces/catalog';
import type { Schemas } from 'libs/api/schemas';
import { formatMoney } from 'libs/format';
import { withNext } from 'libs/next-path';
import { type BusinessFormValues, businessSchema } from 'libs/validation';

import { BusinessFields } from './business-fields';
import styles from './buy.module.css';

interface ServicesStepProps {
  /** Sin sesión no se sabe si ya tiene cilindros: para recargar hay que entrar. */
  isGuest: boolean;
  options: PurchaseOptions;
  lines: Record<string, number>;
  onChange: (productId: string, quantity: number) => void;
  /** En la primera compra se puede decir que es para un negocio, que puede tener más cilindros. */
  isBusiness: boolean;
  business: Schemas['BusinessInput'] | null;
  onBusinessChange: (isBusiness: boolean) => void;
  onContinue: (business: Schemas['BusinessInput'] | null) => void;
}

/** Por qué no se puede comprar un servicio ahora (máximo 0). */
const unavailableKey = (option: PurchaseOption) =>
  option.type === 'newCylinder'
    ? 'buyPage.services.newCylinderLimit'
    : option.type === 'refill'
      ? 'buyPage.services.noCylinders'
      : 'buyPage.services.unavailable';

/** Paso 1: solo lo que el cliente puede comprar, con su máximo. */
export const ServicesStep = ({
  isGuest,
  options,
  lines,
  onChange,
  isBusiness,
  business,
  onBusinessChange,
  onContinue,
}: ServicesStepProps) => {
  const { t, i18n } = useTranslation();
  const [showError, setShowError] = useState(false);
  const businessForm = useForm<BusinessFormValues>({
    resolver: zodResolver(businessSchema),
    defaultValues: {
      businessType: business?.businessType ?? '',
      businessName: business?.businessName ?? '',
      taxId: business?.taxId ?? '',
    },
  });
  const hasItems = Object.values(lines).some((quantity) => quantity > 0);

  const submit = () => {
    if (!hasItems) {
      setShowError(true);
    } else if (isBusiness) {
      void businessForm.handleSubmit((values) => onContinue(values as Schemas['BusinessInput']))();
    } else {
      onContinue(null);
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
                    t(unavailableKey(option), { count: options.heldCylinders })
                  ) : option.type === 'newCylinder' ? (
                    t(`buyPage.services.${isGuest ? 'guestCylinderHint' : 'newCylinderHint'}`, {
                      count: options.heldCylinders,
                      limit: options.heldCylinders + option.maxQuantity,
                    })
                  ) : option.type === 'refill' ? (
                    t('buyPage.services.refillHint', { count: option.maxQuantity })
                  ) : (
                    t(`products.items.${option.slug}.audience`)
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

      {!options.hasBought && (
        <div className={styles.business}>
          <CheckboxField
            label={t('buyPage.services.isBusiness')}
            checked={isBusiness}
            onChange={(event) => onBusinessChange(event.target.checked)}
          />
          {isBusiness && <BusinessFields form={businessForm} />}
        </div>
      )}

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
