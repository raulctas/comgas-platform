import { ArrowRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';

import styles from './home.module.css';
import { HeroIllustration } from './hero-illustration';

export const HeroSection = () => {
  const { t } = useTranslation();

  return (
    <section className={styles.hero} aria-labelledby="home-title">
      <div className={`${styles.container} ${styles.heroInner}`}>
        <div className={styles.heroText}>
          <p className={styles.eyebrow}>{t('home.hero.eyebrow')}</p>
          <h1 id="home-title">{t('home.title')}</h1>
          <p className={styles.lead}>{t('home.hero.lead')}</p>
          <div className={styles.ctas}>
            <ButtonLink
              to={routes.contract}
              size="lg"
              iconEnd={<ArrowRight aria-hidden="true" size={20} />}
            >
              {t('home.hero.contractCta')}
            </ButtonLink>
            <ButtonLink to={routes.buy} size="lg" variant="secondary">
              {t('home.hero.buyCta')}
            </ButtonLink>
          </div>
          <p className={styles.heroNote}>{t('home.hero.note')}</p>
        </div>
        <div className={styles.heroArt}>
          <HeroIllustration />
        </div>
      </div>
    </section>
  );
};
