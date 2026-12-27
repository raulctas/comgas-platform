import { Clock, MapPin, Package, Phone } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import type { PickupPoint } from 'interfaces/catalog';
import { capitalize, formatOpeningHours } from 'libs/format';

import styles from './pickup-point-card.module.css';

interface PickupPointCardProps {
  pickupPoint: PickupPoint;
  headingLevel?: 3 | 4;
  /** Nombres de los servicios que ofrece, ya traducidos. */
  services?: string[];
  /** Disculpas por lo agotado. */
  soldOut?: string[];
}

/** Punto de entrega: nombre, lugar, dirección, horario (hora de Cuba) y teléfono. */
export const PickupPointCard = ({
  pickupPoint,
  headingLevel = 3,
  services,
  soldOut = [],
}: PickupPointCardProps) => {
  const { t, i18n } = useTranslation();
  const Heading = `h${headingLevel}` as const;
  const hours = formatOpeningHours(pickupPoint.openingHours, i18n.language);

  return (
    <article className={styles.card}>
      <div className={styles.header}>
        {pickupPoint.isProvisional && (
          <p className={styles.provisional}>{t('pickupPoints.provisional')}</p>
        )}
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
        {services && services.length > 0 && (
          <div className={styles.row}>
            <dt>
              <Package aria-hidden="true" size={18} />
              <span className="visually-hidden">{t('pickupPoints.services')}</span>
            </dt>
            <dd>{new Intl.ListFormat(i18n.language, { type: 'conjunction' }).format(services)}</dd>
          </div>
        )}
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
      {soldOut.map((text) => (
        <p key={text} className={styles.soldOut}>
          {text}
        </p>
      ))}
      {pickupPoint.isProvisional && (
        <p className={styles.provisionalNote}>{t('pickupPoints.provisionalNote')}</p>
      )}
    </article>
  );
};
