import { useTranslation } from 'react-i18next';
import { Link } from 'react-router-dom';

import { BrandLogo } from 'components/brand-logo';
import { FOOTER_LINKS, LEGAL_SECTION } from 'constants/navigation';
import { LEGAL_ENTITIES } from 'data/legal-entities';

import styles from './site-footer.module.css';

/** Pie: quién vende y quién entrega, enlaces rápidos y textos legales. */
export const SiteFooter = () => {
  const { t } = useTranslation();
  const year = new Date().getFullYear();

  return (
    <footer className={styles.footer}>
      <div className={styles.inner}>
        <div className={styles.brand}>
          <BrandLogo tone="dark" />
          <p className={styles.tagline}>{t('footer.tagline')}</p>
        </div>

        <section className={styles.column} aria-labelledby="footer-who">
          <h2 id="footer-who" className={styles.title}>
            {t('footer.whoIsWho')}
          </h2>
          <dl className={styles.entities}>
            <div>
              <dt>{t('footer.sellerRole')}</dt>
              <dd>
                <strong>{LEGAL_ENTITIES.seller.legalName}</strong>
                <span>{t('footer.sellerCountry')}</span>
              </dd>
            </div>
            <div>
              <dt>{t('footer.providerRole')}</dt>
              <dd>
                <strong>{LEGAL_ENTITIES.deliveryProvider.legalName}</strong>
                <span>{t('footer.providerCountry')}</span>
              </dd>
            </div>
          </dl>
        </section>

        <nav className={styles.column} aria-labelledby="footer-links">
          <h2 id="footer-links" className={styles.title}>
            {t('footer.links')}
          </h2>
          <ul className={styles.links}>
            {FOOTER_LINKS.map((item) => (
              <li key={item.id}>
                <Link to={item.to}>{t(`nav.items.${item.id}`)}</Link>
              </li>
            ))}
          </ul>
        </nav>

        <nav className={styles.column} aria-labelledby="footer-legal">
          <h2 id="footer-legal" className={styles.title}>
            {t(`nav.sections.${LEGAL_SECTION.id}`)}
          </h2>
          <ul className={styles.links}>
            {LEGAL_SECTION.items.map((item) => (
              <li key={item.id}>
                <Link to={item.to}>{t(`nav.items.${item.id}`)}</Link>
              </li>
            ))}
          </ul>
        </nav>
      </div>

      <div className={styles.bottom}>
        <p>{t('footer.copyright', { year })}</p>
        <p>{t('footer.prices')}</p>
      </div>
    </footer>
  );
};
