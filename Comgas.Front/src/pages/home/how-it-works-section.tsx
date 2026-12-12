import { FileSignature, QrCode, ShoppingCart } from 'lucide-react';
import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { routes } from 'constants/routes';

import styles from './home.module.css';

const STEPS = [
  { id: 'contract', Icon: FileSignature },
  { id: 'buy', Icon: ShoppingCart },
  { id: 'pickup', Icon: QrCode },
] as const;

export const HowItWorksSection = () => {
  const { t } = useTranslation();

  return (
    <section className={`${styles.section} ${styles.tinted}`} aria-labelledby="home-how">
      <div className={styles.container}>
        <header className={styles.sectionHeader}>
          <p className={styles.eyebrow}>{t('home.howItWorks.eyebrow')}</p>
          <h2 id="home-how">{t('home.howItWorks.title')}</h2>
        </header>

        <ol className={styles.steps}>
          {STEPS.map(({ id, Icon }, index) => (
            <li key={id} className={styles.step}>
              <span className={styles.stepNumber} aria-hidden="true">
                {index + 1}
              </span>
              <Icon aria-hidden="true" size={28} className={styles.stepIcon} />
              <h3 className={styles.stepTitle}>{t(`home.howItWorks.steps.${id}.title`)}</h3>
              <p>{t(`home.howItWorks.steps.${id}.text`)}</p>
            </li>
          ))}
        </ol>

        <p className={styles.sectionFooter}>
          <Link to={routes.howItWorks}>{t('home.howItWorks.more')}</Link>
        </p>
      </div>
    </section>
  );
};
