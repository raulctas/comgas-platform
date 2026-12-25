import { ArrowRight, RefreshCw } from 'lucide-react';
import { useTranslation } from 'react-i18next';

import { ButtonLink } from 'components/button';
import { routes } from 'constants/routes';

import styles from './home.module.css';
import { HeroIllustration } from './hero-illustration';
import { useLastPurchase } from './use-last-purchase';

export const HeroSection = () => {
  const { t } = useTranslation();
  // A quien ya compró, lo principal es repetir; comprar otra cosa pasa a segundo plano.
  const last = useLastPurchase();

  return (
    <section className={styles.hero} aria-labelledby="home-title">
      <div className={`${styles.container} ${styles.heroInner}`}>
        <div className={styles.heroText}>
          <p className={styles.eyebrow}>{t('home.hero.eyebrow')}</p>
          <h1 id="home-title">{t('home.title')}</h1>
          <p className={styles.lead}>{t('home.hero.lead')}</p>
          {last && (
            <div className={styles.repeat}>
              <ButtonLink
                to={routes.repeatOrder(last.reservationCode)}
                size="lg"
                iconStart={<RefreshCw aria-hidden="true" size={20} />}
              >
                {t('home.hero.repeatCta')}
              </ButtonLink>
              <p className={styles.heroNote}>
                {t('myOrders.items', { count: last.itemsQuantity })} ·{' '}
                {t('myOrders.collects', {
                  point: last.pickupPointName,
                  name: last.pickupFullName,
                })}
              </p>
            </div>
          )}
          <div className={styles.ctas}>
            <ButtonLink
              to={routes.buy}
              size="lg"
              variant={last ? 'secondary' : 'primary'}
              iconEnd={<ArrowRight aria-hidden="true" size={20} />}
            >
              {t('home.hero.buyCta')}
            </ButtonLink>
            <ButtonLink to={routes.howItWorks} size="lg" variant={last ? 'outline' : 'secondary'}>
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
