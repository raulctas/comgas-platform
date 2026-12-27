import { Cylinder, Siren, TriangleAlert, Truck } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { useContent } from 'hooks/use-content';

import styles from './safety.module.css';

interface SummaryCard {
  title: string;
  items: string[];
  /** Texto del enlace al apartado de la guía que lo explica. */
  link?: string;
}

/** Bomberos en Cuba. */
const FIRE_SERVICE_PHONE = '105';

const CARDS = [
  { id: 'use', icon: Cylinder, section: 'location' },
  { id: 'transport', icon: Truck, section: null },
  { id: 'warnings', icon: TriangleAlert, section: 'limits' },
  { id: 'emergency', icon: Siren, section: 'emergency' },
] as const;

/** Lo imprescindible de la guía, de un vistazo, antes de los pasos completos. */
export const SafetySummary = () => {
  const { t } = useTranslation();
  const content = useContent();

  return (
    <div className={styles.summary}>
      <h2>{t('safetyPage.summary.title')}</h2>
      <ul className={styles.cards}>
        {CARDS.map(({ id, icon: Icon, section }) => {
          const card = content<SummaryCard>(`safetyPage.summary.cards.${id}`);
          return (
            <li key={id} className={`${styles.card} ${styles[id]}`}>
              <h3>
                <span className={styles.cardIcon}>
                  <Icon aria-hidden="true" size={24} />
                </span>
                {card.title}
              </h3>
              <ul className={styles.cardItems}>
                {card.items.map((item) => (
                  <li key={item}>{item}</li>
                ))}
              </ul>
              {id === 'emergency' && (
                <a href={`tel:${FIRE_SERVICE_PHONE}`}>
                  {t('safetyPage.summary.call', { phone: FIRE_SERVICE_PHONE })}
                </a>
              )}
              {section && <a href={`#${section}`}>{card.link}</a>}
            </li>
          );
        })}
      </ul>
    </div>
  );
};
