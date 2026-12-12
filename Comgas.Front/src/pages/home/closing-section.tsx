import { HeartHandshake } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';

import styles from './home.module.css';

/** Llamada final, pensada para el familiar que paga desde fuera de Cuba. */
export const ClosingSection = () => {
  const { t } = useTranslation();

  return (
    <section className={styles.closing} aria-labelledby="home-closing">
      <div className={`${styles.container} ${styles.closingInner}`}>
        <HeartHandshake aria-hidden="true" size={40} className={styles.closingIcon} />
        <div className={styles.closingText}>
          <h2 id="home-closing">{t('home.closing.title')}</h2>
          <p>{t('home.closing.text')}</p>
        </div>
        <div className={styles.ctas}>
          <ButtonLink to={routes.buy} size="lg">
            {t('home.hero.buyCta')}
          </ButtonLink>
          <ButtonLink to={routes.contract} size="lg" variant="secondary">
            {t('home.hero.contractCta')}
          </ButtonLink>
        </div>
      </div>
    </section>
  );
};
