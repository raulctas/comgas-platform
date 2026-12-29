import { ArrowRight, Info } from 'lucide-react';
import { useState } from 'react';
import { Trans, useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { Button } from 'components/button';
import { Badge } from 'components/panel';
import { QuantityStepper } from 'components/quantity-stepper';
import { routes } from 'constants/routes';
import { useFirstError } from 'hooks/use-first-error';
import type { PickupPoint, PurchaseOption, PurchaseOptions } from 'interfaces/catalog';
import { formatDay, formatMoney, localized } from 'libs/format';
import { withNext } from 'libs/next-path';

import styles from './buy.module.css';
import { PointPicker } from './point-picker';
import { stockAt } from './point-stock';

interface ServicesStepProps {
  /** Sin sesión no se sabe si ya tiene cilindros: para recargar hay que entrar. */
  isGuest: boolean;
  /** Lo que puede comprar, sin contar lo que queda en el punto. */
  options: PurchaseOptions;
  points: PickupPoint[];
  pickupPoint?: PickupPoint;
  lines: Record<string, number>;
  /** Lo que quiere, aunque en este punto no se pueda. */
  wantedIds: string[];
  onPointChange: (pickupPointId: string | undefined) => void;
  onChange: (productId: string, quantity: number) => void;
  onContinue: () => void;
}

/** Por qué no se puede comprar un servicio ahora (máximo 0). */
const unavailableKey = (option: PurchaseOption) =>
  option.type === 'refill' ? 'buyPage.services.noCylinders' : 'buyPage.services.unavailable';

/** Por qué no se puede añadir ni uno más: no quedan en el punto o es el máximo por pedido. */
const limitKey = (option: PurchaseOption, stock: number) => {
  if (stock < option.maxQuantity) return 'buyPage.services.limitStock';
  if (option.type === 'newCylinder') return 'buyPage.services.limitNewCylinder';
  return option.type === 'refill' ? 'buyPage.services.limitRefill' : 'buyPage.services.limitOther';
};

/** Paso 1: el punto de entrega y, después, los productos, con lo que se puede comprar en él. */
export const ServicesStep = ({
  isGuest,
  options,
  points,
  pickupPoint,
  lines,
  wantedIds,
  onPointChange,
  onChange,
  onContinue,
}: ServicesStepProps) => {
  const { t, i18n } = useTranslation();
  const [showError, setShowError] = useState(false);
  const { formRef, goToFirstError } = useFirstError();
  const hasItems = Object.values(lines).some((quantity) => quantity > 0);

  const submit = () => {
    if (!pickupPoint || !hasItems) {
      setShowError(true);
      goToFirstError();
    } else {
      onContinue();
    }
  };

  return (
    <form
      ref={formRef}
      className={styles.stepForm}
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        submit();
      }}
    >
      <PointPicker
        options={options}
        points={points}
        productIds={wantedIds}
        pickupPointId={pickupPoint?.id}
        showErrors={showError}
        onChange={onPointChange}
      />
      {!pickupPoint && <p className={styles.muted}>{t('buyPage.services.pointFirst')}</p>}
      {pickupPoint && (
        <ul className={styles.options}>
          {options.options.map((option) => {
            const name = localized(option.name, i18n.language);
            const quantity = lines[option.productId] ?? 0;
            const stock = stockAt(pickupPoint, option.productId);
            const max = Math.min(option.maxQuantity, stock);
            const available = max > 0;
            const isOffered = pickupPoint.productIds.includes(option.productId);
            const isSoldOut = isOffered && stock === 0;
            const backOn = pickupPoint.backOnSale[option.productId];
            const isElsewhere =
              isSoldOut && points.some((point) => stockAt(point, option.productId) > 0);
            return (
              <li
                key={option.productId}
                className={`${styles.option} ${available ? '' : styles.unavailable}`}
              >
                <div className={styles.optionText}>
                  <div className={styles.optionHead}>
                    <h3 className={styles.optionName}>{name}</h3>
                    {isSoldOut && <Badge tone="error">{t('buyPage.services.soldOutBadge')}</Badge>}
                    {!isOffered && (
                      <Badge tone="neutral">{t('buyPage.services.notOfferedBadge')}</Badge>
                    )}
                  </div>
                  <p className={styles.optionPrice}>
                    {formatMoney(option.price, i18n.language)}{' '}
                    <span className={styles.muted}>
                      {t(`products.items.${option.slug}.priceUnit`, '')}
                    </span>
                  </p>
                  <p className={isSoldOut ? styles.soldOut : styles.muted}>
                    {isSoldOut ? (
                      <>
                        {t(backOn ? 'buyPage.services.soldOutUntil' : 'buyPage.services.soldOut', {
                          date: backOn && formatDay(backOn, i18n.language),
                        })}
                        {isElsewhere && ` ${t('buyPage.services.soldOutElsewhere')}`}
                      </>
                    ) : !isOffered ? (
                      t('buyPage.services.notOffered')
                    ) : isGuest && option.type === 'refill' ? (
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
                      t(unavailableKey(option))
                    ) : option.type === 'newCylinder' ? (
                      t('buyPage.services.newCylinderHint', { limit: option.maxQuantity })
                    ) : option.type === 'refill' ? (
                      t('buyPage.services.refillHint', { count: option.maxQuantity })
                    ) : (
                      t(`products.items.${option.slug}.audience`, '')
                    )}
                  </p>
                  {available && stock < option.maxQuantity && quantity < max && (
                    <p className={styles.lastItems}>
                      {t('buyPage.services.left', { count: stock })}
                    </p>
                  )}
                  <div role="status">
                    {available && quantity >= max && (
                      <p className={styles.limit}>
                        <Info aria-hidden="true" size={16} />
                        <span>{t(limitKey(option, stock), { count: max })}</span>
                      </p>
                    )}
                  </div>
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
                  max={max}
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
      )}

      {showError && pickupPoint && !hasItems && (
        <p className={styles.stepError} role="alert" tabIndex={-1}>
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
