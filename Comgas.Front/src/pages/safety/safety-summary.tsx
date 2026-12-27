import { Cylinder, Siren, TriangleAlert, Truck } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { useContent } from 'hooks/use-content';
import warnings from 'src/assets/safety/advertencias.svg';
import emergency from 'src/assets/safety/si-hueles-a-gas.svg';
import transport from 'src/assets/safety/transporte.svg';
import use from 'src/assets/safety/uso-correcto.svg';

import { SafetyImage } from './safety-image';
import styles from './safety.module.css';

interface SummaryCard {
  title: string;
  items: string[];
  imageAlt: string;
  /** Texto del enlace al apartado de la guía que lo explica. */
  link?: string;
}

/** Bomberos en Cuba. */
const FIRE_SERVICE_PHONE = '105';

const CARDS = [
  { id: 'use', icon: Cylinder, image: use, section: 'location' },
  { id: 'transport', icon: Truck, image: transport, section: null },
  { id: 'warnings', icon: TriangleAlert, image: warnings, section: 'limits' },
  { id: 'emergency', icon: Siren, image: emergency, section: 'emergency' },
] as const;

/** Lo imprescindible de la guía, de un vistazo, antes de los pasos completos. */
export const SafetySummary = () => {
  const { t } = useTranslation();
  const content = useContent();

  return (
    <div className={styles.summary}>
      <h2>{t('safetyPage.summary.title')}</h2>
      <ul className={styles.cards}>
        {CARDS.map(({ id, icon: Icon, image, section }) => {
          const card = content<SummaryCard>(`safetyPage.summary.cards.${id}`);
          return (
            <li key={id} className={`${styles.card} ${styles[id]}`}>
              <h3>
                <span className={styles.cardIcon}>
                  <Icon aria-hidden="true" size={24} />
                </span>
                {card.title}
              </h3>
              <SafetyImage src={image} alt={card.imageAlt} />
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
