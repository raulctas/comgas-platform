import { Clock, MapPin } from 'lucide-react';
import { useState } from 'react';
import { useTranslation } from 'react-i18next';

import { SelectField } from 'components/select-field';
import { useSoldOutTexts } from 'hooks/use-sold-out-texts';
import type { PickupPoint, PurchaseOptions } from 'interfaces/catalog';
import { capitalize, formatOpeningHours, localized } from 'libs/format';

import styles from './buy.module.css';

interface PointPickerProps {
  options: PurchaseOptions;
  points: PickupPoint[];
  /** Lo que ya ha elegido: en cada punto se avisa de lo que no hay, para poder compararlos. */
  productIds: string[];
  pickupPointId?: string;
  showErrors: boolean;
  onChange: (pickupPointId: string | undefined) => void;
}

const placeOf = ({ municipalityName, provinceName }: PickupPoint) =>
  `${municipalityName} (${provinceName})`;

/** El municipio y el punto de entrega. Va antes que los productos: lo que se puede comprar depende del punto. */
export const PointPicker = ({
  options,
  points,
  productIds,
  pickupPointId,
  showErrors,
  onChange,
}: PointPickerProps) => {
  const { t, i18n } = useTranslation();
  const soldOutTexts = useSoldOutTexts();
  const selected = points.find(({ id }) => id === pickupPointId);
  const places = [...new Set(points.map(placeOf))].sort((a, b) => a.localeCompare(b, 'es'));
  const [place, setPlace] = useState(selected ? placeOf(selected) : '');

  const changePlace = (next: string) => {
    setPlace(next);
    // Si solo hay uno, no hay nada que elegir.
    const inPlace = points.filter((point) => placeOf(point) === next);
    onChange(inPlace.length === 1 ? inPlace[0].id : undefined);
  };

  const productName = (id: string) => {
    const option = options.options.find(({ productId }) => productId === id);
    return option ? localized(option.name, i18n.language) : '';
  };

  return (
    <>
      <SelectField
        label={t('buyPage.pickup.place')}
        placeholder={t('buyPage.pickup.placePlaceholder')}
        required
        options={places.map((value) => ({ value, label: value }))}
        value={place}
        error={showErrors && !place && t('buyPage.pickup.choosePlace')}
        onChange={(event) => changePlace(event.target.value)}
      />

      {place && (
        <fieldset className={styles.points}>
          <legend className={styles.legend}>{t('buyPage.pickup.point')}</legend>
          {points
            .filter((point) => placeOf(point) === place)
            .map((point) => {
              const lacking = productIds.filter((id) => !point.productIds.includes(id));
              const exhausted = productIds.filter((id) => point.soldOutProductIds.includes(id));
              return (
                <label key={point.id} className={styles.point}>
                  <input
                    type="radio"
                    name="pickupPoint"
                    value={point.id}
                    checked={point.id === pickupPointId}
                    onChange={() => onChange(point.id)}
                  />
                  <span className={styles.pointBody}>
                    <span className={styles.pointName}>
                      {point.name}
                      {point.id === options.suggestedPickupPointId && (
                        <span className={styles.badge}>{t('buyPage.pickup.last')}</span>
                      )}
                    </span>
                    <span className={styles.pointLine}>
                      <MapPin aria-hidden="true" size={16} />
                      {point.address}
                    </span>
                    <span className={styles.pointLine}>
                      <Clock aria-hidden="true" size={16} />
                      {formatOpeningHours(point.openingHours, i18n.language)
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
                    {soldOutTexts(point, exhausted, productName).map((text) => (
                      <span key={text} className={styles.pointMissing}>
                        {text}
                      </span>
                    ))}
                    {lacking.length > 0 && (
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
      {showErrors && place && !selected && (
        <p className={styles.stepError} role="alert" tabIndex={-1}>
          {t('buyPage.pickup.choose')}
        </p>
      )}
    </>
  );
};
