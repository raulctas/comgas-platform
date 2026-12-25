import { ArrowRight } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';

import styles from './home.module.css';
import { HeroIllustration } from './hero-illustration';
import { RepeatLastOrder } from './repeat-last-order';

export const HeroSection = () => {
  const { t } = useTranslation();

  return (
    <section className={styles.hero} aria-labelledby="home-title">
      <div className={`${styles.container} ${styles.heroInner}`}>
        <div className={styles.heroText}>
          <p className={styles.eyebrow}>{t('home.hero.eyebrow')}</p>
          <h1 id="home-title">{t('home.title')}</h1>
          <p className={styles.lead}>{t('home.hero.lead')}</p>
          <RepeatLastOrder />
          <div className={styles.ctas}>
            <ButtonLink
              to={routes.buy}
              size="lg"
              iconEnd={<ArrowRight aria-hidden="true" size={20} />}
            >
              {t('home.hero.buyCta')}
            </ButtonLink>
            <ButtonLink to={routes.howItWorks} size="lg" variant="secondary">
              {t('home.hero.howCta')}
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
