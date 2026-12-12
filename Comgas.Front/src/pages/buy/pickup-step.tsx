import { ArrowRight, Clock, MapPin } from 'lucide-react';
import { useEffect, useState } from 'react';
import { useTranslation } from 'react-i18next';

import { Alert } from 'components/alert';
import { Button } from 'components/button';
import { Spinner } from 'components/spinner';
import type { PickupPoint, PurchaseOptions } from 'interfaces/catalog';
import { capitalize, formatOpeningHours } from 'libs/format';
import { usePickupPoints } from 'queries/pickup-points';

import styles from './buy.module.css';

interface PickupStepProps {
  options: PurchaseOptions;
  /** Servicios elegidos: el punto tiene que ofrecerlos todos. */
  productIds: string[];
  pickupPointId?: string;
  onChange: (pickupPoint: PickupPoint) => void;
  onContinue: () => void;
}

/** Paso 3: puntos del municipio del contrato (o de su provincia); solo se eligen los que ofrecen todo. */
export const PickupStep = ({
  options,
  productIds,
  pickupPointId,
  onChange,
  onContinue,
}: PickupStepProps) => {
  const { t, i18n } = useTranslation();
  const [wholeProvince, setWholeProvince] = useState(false);
  const points = usePickupPoints(
    wholeProvince ? { provinceId: options.provinceId } : { municipalityId: options.municipalityId },
  );
  const [showError, setShowError] = useState(false);

  // Sin puntos en el municipio: se muestran los de la provincia.
  useEffect(() => {
    if (!wholeProvince && points.data?.length === 0) {
      setWholeProvince(true);
    }
  }, [points.data, wholeProvince]);

  const missing = (point: PickupPoint) => productIds.filter((id) => !point.productIds.includes(id));
  const selected = points.data?.find(({ id }) => id === pickupPointId);
  const selectedIsValid = Boolean(selected && missing(selected).length === 0);

  // Viene marcado el punto ya elegido o, si no vale, el sugerido (el último elegido o el
  // primero del municipio), siempre que ofrezca todo lo seleccionado.
  useEffect(() => {
    if (!points.data) {
      return;
    }
    const suggested = points.data.find(({ id }) => id === options.suggestedPickupPointId);
    const preferred = [selected, suggested].find((point) => point && missing(point).length === 0);
    if (preferred) {
      onChange(preferred);
    }
    // eslint-disable-next-line react-hooks/exhaustive-deps -- solo al llegar los puntos
  }, [points.data]);

  const productName = (id: string) => {
    const option = options.options.find(({ productId }) => productId === id);
    return option ? t(`products.items.${option.slug}.name`) : '';
  };

  return (
    <>
      <p className={styles.muted}>
        {t(wholeProvince ? 'buyPage.pickup.inProvince' : 'buyPage.pickup.inMunicipality', {
          municipality: options.municipalityName,
          province: options.provinceName,
        })}
      </p>
      <Alert variant="info">{t('buyPage.pickup.rules')}</Alert>

      {points.isPending && <Spinner label={t('home.pickupFinder.loading')} />}

      {points.data && (
        <fieldset className={styles.points}>
          <legend className="visually-hidden">{t('buyPage.steps.pickup')}</legend>
          {points.data.map((point) => {
            const lacking = missing(point);
            const disabled = lacking.length > 0;
            const hours = formatOpeningHours(point.openingHours, i18n.language);
            return (
              <label
                key={point.id}
                className={`${styles.point} ${disabled ? styles.pointDisabled : ''}`}
              >
                <input
                  type="radio"
                  name="pickupPoint"
                  value={point.id}
                  checked={point.id === pickupPointId}
                  disabled={disabled}
                  onChange={() => {
                    setShowError(false);
                    onChange(point);
                  }}
                />
                <span className={styles.pointBody}>
                  <span className={styles.pointName}>
                    {point.name}
                    {point.id === options.suggestedPickupPointId && (
                      <span className={styles.badge}>{t('buyPage.pickup.suggested')}</span>
                    )}
                  </span>
                  <span className={styles.pointLine}>
                    <MapPin aria-hidden="true" size={16} />
                    {point.address}
                  </span>
                  <span className={styles.pointLine}>
                    <Clock aria-hidden="true" size={16} />
                    {hours
                      .map((line) =>
                        t('pickupPoints.hoursLine', {
                          days: capitalize(line.days, i18n.language),
                          opensAt: line.opensAt,
                          closesAt: line.closesAt,
                        }),
                      )
                      .join(' · ')}{' '}
                    {t('common.cubaTime')}
                  </span>
                  {disabled && (
                    <span className={styles.pointMissing}>
                      {t('buyPage.pickup.missing', {
                        services: new Intl.ListFormat(i18n.language).format(
                          lacking.map(productName),
                        ),
                      })}
                    </span>
                  )}
                </span>
              </label>
            );
          })}
        </fieldset>
      )}

      <div>
        <button
          type="button"
          className={styles.linkButton}
          onClick={() => setWholeProvince((value) => !value)}
        >
          {t(wholeProvince ? 'buyPage.pickup.onlyMunicipality' : 'buyPage.pickup.wholeProvince', {
            municipality: options.municipalityName,
            province: options.provinceName,
          })}
        </button>
      </div>

      {showError && !selectedIsValid && (
        <p className={styles.stepError} role="alert">
          {t('buyPage.pickup.choose')}
        </p>
      )}

      <div>
        <Button
          onClick={() => (selectedIsValid ? onContinue() : setShowError(true))}
          iconEnd={<ArrowRight aria-hidden="true" size={18} />}
        >
          {t('buyPage.continue')}
        </Button>
      </div>
    </>
  );
};
