import { Clock, MapPin, Phone } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import type { PickupPoint } from 'interfaces/catalog';
import { capitalize, formatOpeningHours } from 'libs/format';

import styles from './pickup-point-card.module.css';

interface PickupPointCardProps {
  pickupPoint: PickupPoint;
  headingLevel?: 3 | 4;
}

/** Punto de entrega: nombre, lugar, dirección, horario (hora de Cuba) y teléfono. */
export const PickupPointCard = ({ pickupPoint, headingLevel = 3 }: PickupPointCardProps) => {
  const { t, i18n } = useTranslation();
  const Heading = `h${headingLevel}` as const;
  const hours = formatOpeningHours(pickupPoint.openingHours, i18n.language);

  return (
    <article className={styles.card}>
      <div>
        <Heading className={styles.name}>{pickupPoint.name}</Heading>
        <p className={styles.place}>
          {pickupPoint.municipalityName}, {pickupPoint.provinceName}
        </p>
      </div>

      <dl className={styles.details}>
        <div className={styles.row}>
          <dt>
            <MapPin aria-hidden="true" size={18} />
            <span className="visually-hidden">{t('pickupPoints.address')}</span>
          </dt>
          <dd>
            {pickupPoint.address}
            {pickupPoint.directions && (
              <span className={styles.muted}>{pickupPoint.directions}</span>
            )}
          </dd>
        </div>
        <div className={styles.row}>
          <dt>
            <Clock aria-hidden="true" size={18} />
            <span className="visually-hidden">{t('pickupPoints.openingHours')}</span>
          </dt>
          <dd>
            {hours.length === 0
              ? t('pickupPoints.closed')
              : hours.map((line) => (
                  <span key={line.days}>
                    {t('pickupPoints.hoursLine', {
                      days: capitalize(line.days, i18n.language),
                      opensAt: line.opensAt,
                      closesAt: line.closesAt,
                    })}
                  </span>
                ))}
            <span className={styles.muted}>{t('common.cubaTime')}</span>
          </dd>
        </div>
        {pickupPoint.phone && (
          <div className={styles.row}>
            <dt>
              <Phone aria-hidden="true" size={18} />
              <span className="visually-hidden">{t('pickupPoints.phone')}</span>
            </dt>
            <dd>
              <a href={`tel:${pickupPoint.phone.replace(/\s/g, '')}`}>{pickupPoint.phone}</a>
            </dd>
          </div>
        )}
      </dl>
    </article>
  );
};
